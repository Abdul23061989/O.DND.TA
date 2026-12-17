namespace O.DND.TA.PatientManagement.Shared.Models;

public sealed record CountryCodeOption(string Value, string Label);

public static class CountryCodes
{
    public static IReadOnlyList<CountryCodeOption> All { get; } = Array.AsReadOnly<CountryCodeOption>(
    [
        new("+1", "+1 (USA/Canada)"),
        new("+44", "+44 (UK)"),
        new("+91", "+91 (India)"),
        new("+61", "+61 (Australia)"),
        new("+86", "+86 (China)"),
        new("+33", "+33 (France)"),
        new("+49", "+49 (Germany)"),
        new("+39", "+39 (Italy)"),
        new("+81", "+81 (Japan)"),
        new("+82", "+82 (South Korea)"),
        new("+55", "+55 (Brazil)"),
        new("+27", "+27 (South Africa)"),
        new("+234", "+234 (Nigeria)")
    ]);
}
