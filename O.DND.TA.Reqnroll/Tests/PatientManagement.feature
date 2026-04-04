Feature: PatientManagementService
  As a stakeholder
  I want to verify PatientManagement API behavior
  So that the system is healthy and returns expected patient data

  Scenario: Verify health and patient endpoints
    Given the PatientManagement API is running
    When I request the health endpoint
    Then the status should be successful
    And response contains "Healthy"

  Scenario: Verify patient list returns known patient
    Given the PatientManagement API is running
    When I request the patient list endpoint
    Then the status should be successful
    And response contains "Alice Johnson"