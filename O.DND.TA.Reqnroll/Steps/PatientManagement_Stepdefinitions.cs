using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;
using O.DND.TA.PatientManagement;

namespace O.DND.TA.Steps;

[Binding]
public class PatientManagement_Stepdefinitions
{
    private WebApplicationFactory<Program>? _factory;
    private HttpResponseMessage? _response;

    [Given("the PatientManagement API is running")]
    public void GivenThePatientManagementAPIIsRunning()
    {
        _factory = new WebApplicationFactory<Program>();
    }

    [When("I request the health endpoint")]
    public async Task WhenIRequestTheHealthEndpoint()
    {
        _response = await _factory!.CreateClient().GetAsync("/health");
    }

    [When("I request the patient list endpoint")]
    public async Task WhenIRequestThePatientListEndpoint()
    {
        _response = await _factory!.CreateClient().GetAsync("/api/patients");
    }

    [Then("the status should be successful")]
    public void ThenTheStatusShouldBeSuccessful()
    {
        Assert.That(_response?.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Then("response contains \"(.*)\"")]
    public async Task ThenResponseContains(string expectedText)
    {
        var body = await _response!.Content.ReadAsStringAsync();
        Assert.That(body, Does.Contain(expectedText));
    }
}
