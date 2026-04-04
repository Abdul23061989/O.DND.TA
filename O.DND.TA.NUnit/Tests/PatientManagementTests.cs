using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;
using Shouldly;

namespace O.DND.TA.NUnit.Tests;

[TestFixture]
public class PatientManagementTests
{
    [Test]
    public async Task HealthEndpoint_ReturnsHealthyJson()
    {
        await using var factory = new WebApplicationFactory<O.DND.TA.PatientManagement.Program>();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("Healthy");
    }

    [Test]
    public async Task ApiPatients_ReturnsList()
    {
        await using var factory = new WebApplicationFactory<O.DND.TA.PatientManagement.Api.Program>();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/patients");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("Alice");
        body.ShouldContain("Johnson");
        body.ShouldContain("Miguel");
        body.ShouldContain("Santos");
    }
}