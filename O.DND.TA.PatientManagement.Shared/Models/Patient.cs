using System.Text.Json.Serialization;

namespace O.DND.TA.PatientManagement.Shared.Models;

public class Patient
{
    public string Id { get; set; } = string.Empty; // CUPID (numbers only)
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string IdType { get; set; } = string.Empty;
    public string IdentificationNumber { get; set; } = string.Empty;
    public string ProfileImageUrl { get; set; } = string.Empty;
    
    // New fields
    public string Email { get; set; } = string.Empty;
    public string Occupation { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    
    // Address fields
    public string AddressStreet1 { get; set; } = string.Empty;
    public string AddressStreet2 { get; set; } = string.Empty;
    public string AddressCity { get; set; } = string.Empty;
    public string AddressState { get; set; } = string.Empty;
    public string AddressPincode { get; set; } = string.Empty;
    public string Landmark { get; set; } = string.Empty;
    
    // Additional personal info
    public string MaritalStatus { get; set; } = string.Empty;
    public int NumberOfChildren { get; set; }
    
    // Insurance information
    public string InsuranceCompanyName { get; set; } = string.Empty;
    public string InsurancePolicyNumber { get; set; } = string.Empty;
    
    // Emergency Contact Details (renamed from Parent/Guardian)
    public string EmergencyContactFirstName { get; set; } = string.Empty;
    public string EmergencyContactLastName { get; set; } = string.Empty;
    public string RelationshipWithPatient { get; set; } = string.Empty;

    // For form mapping compatibility
    [JsonIgnore]
    public string StreetAddress { get => AddressStreet1; set => AddressStreet1 = value; }
    
    [JsonIgnore]
    public string City { get => AddressCity; set => AddressCity = value; }
    
    [JsonIgnore]
    public string State { get => AddressState; set => AddressState = value; }
    
    [JsonIgnore]
    public string PostalCode { get => AddressPincode; set => AddressPincode = value; }
    
    [JsonIgnore]
    public string Country { get; set; } = string.Empty;

    // For backward compatibility
    [JsonIgnore]
    public string ParentGuardianFirstName 
    { 
        get => EmergencyContactFirstName; 
        set => EmergencyContactFirstName = value; 
    }
    
    [JsonIgnore]
    public string ParentGuardianLastName 
    { 
        get => EmergencyContactLastName; 
        set => EmergencyContactLastName = value; 
    }

    [JsonIgnore]
    public int Age => DateTime.Now.Year - DateOfBirth.Year - (DateTime.Now.DayOfYear < DateOfBirth.DayOfYear ? 1 : 0);
}
