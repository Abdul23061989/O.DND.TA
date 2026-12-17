using System.ComponentModel.DataAnnotations;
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
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string ProfileImageUrl { get; set; } = string.Empty;
    
    // New fields
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string Email { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string Occupation { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    
    // Address fields
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string AddressStreet1 { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string AddressStreet2 { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string AddressCity { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string AddressState { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string AddressPincode { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string Landmark { get; set; } = string.Empty;
    
    // Additional personal info
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string MaritalStatus { get; set; } = string.Empty;
    public int NumberOfChildren { get; set; }
    
    // Insurance information
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string InsuranceCompanyName { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string InsurancePolicyNumber { get; set; } = string.Empty;
    
    // Emergency Contact Details (renamed from Parent/Guardian)
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string EmergencyContactFirstName { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string EmergencyContactLastName { get; set; } = string.Empty;
    [DisplayFormat(ConvertEmptyStringToNull = false)]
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
