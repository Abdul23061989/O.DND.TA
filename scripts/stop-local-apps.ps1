$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path.TrimEnd('\')
$appHostProject = Join-Path $repoRoot 'src\O.DND.TA.PatientManagement.AppHost\apphost.csproj'
$knownApplications = @{
    'O.DND.TA.PatientManagement.AppHost' = @('apphost.exe')
    'O.DND.TA.PatientManagement.Api' = @('O.DND.TA.PatientManagement.Api.exe')
    'O.DND.TA.PatientManagement' = @('O.DND.TA.PatientManagement.exe')
    'O.DND.TA.PatientPortal' = @('O.DND.TA.PatientPortal.exe')
    'O.DND.TA.DoctorPortal' = @('O.DND.TA.DoctorPortal.exe')
    'O.DND.TA.DataMigrator' = @('O.DND.TA.DataMigrator.exe')
}

function Stop-ProcessesSafely {
    param([object[]] $Processes)

    $stoppedIds = @()
    foreach ($process in $Processes) {
        $runningProcess = Get-Process -Id $process.ProcessId -ErrorAction SilentlyContinue
        if ($null -ne $runningProcess) {
            Write-Host "Stopping $($process.Name) (PID $($process.ProcessId))"
            Stop-Process -Id $process.ProcessId -ErrorAction Stop
            $stoppedIds += $process.ProcessId
        }
    }

    for ($attempt = 0; $attempt -lt 20 -and $stoppedIds.Count -gt 0; $attempt++) {
        $remainingIds = @(
            $stoppedIds | Where-Object {
                $null -ne (Get-Process -Id $_ -ErrorAction SilentlyContinue)
            }
        )
        if ($remainingIds.Count -eq 0) {
            return
        }

        Start-Sleep -Milliseconds 250
    }

    if ($remainingIds.Count -gt 0) {
        throw "Could not stop targeted process ID(s): $($remainingIds -join ', ')."
    }
}

$normalizedAppHostProject = $appHostProject.Replace('/', '\')
$processes = @(Get-CimInstance Win32_Process)
$aspireLaunchers = @(
    $processes | Where-Object {
        $commandLine = ([string]$_.CommandLine).Replace('/', '\')
        $commandLine.IndexOf($normalizedAppHostProject, [StringComparison]::OrdinalIgnoreCase) -ge 0 -and
        (
            ($_.Name -eq 'aspire.exe' -and $commandLine -match '(?i)\brun\b') -or
            ($_.Name -eq 'dotnet.exe' -and $commandLine -match '(?i)aspire\.cli.*\brun\b')
        )
    }
)

Stop-ProcessesSafely @($aspireLaunchers | Sort-Object Name)
Start-Sleep -Seconds 1

$processes = @(Get-CimInstance Win32_Process)
$appProcesses = @(
    foreach ($process in $processes) {
        if ([string]::IsNullOrWhiteSpace($process.ExecutablePath)) {
            continue
        }

        foreach ($project in $knownApplications.Keys) {
            $projectBin = Join-Path $repoRoot "src\$project\bin\"
            $isProjectExecutable = $process.ExecutablePath.StartsWith(
                $projectBin,
                [StringComparison]::OrdinalIgnoreCase
            ) -and $process.Name -in $knownApplications[$project]

            $commandLine = ([string]$process.CommandLine).Replace('/', '\')
            $isProjectDll = $process.Name -eq 'dotnet.exe' -and
                $commandLine.IndexOf($projectBin, [StringComparison]::OrdinalIgnoreCase) -ge 0 -and
                $commandLine.IndexOf("\$project.dll", [StringComparison]::OrdinalIgnoreCase) -ge 0

            if ($isProjectExecutable -or $isProjectDll) {
                $process
                break
            }
        }
    }
)

if ($aspireLaunchers.Count -eq 0 -and $appProcesses.Count -eq 0) {
    Write-Host 'No running OralCare360 AppHost or application processes found.'
}
else {
    Stop-ProcessesSafely $appProcesses
}
