namespace EduApply.Admission.BLL.Candidates;
public sealed record PersonalInformationSnapshot(string FirstName, string LastName, string Email, string? PhoneNumber, DateOnly DateOfBirth, string City, string AddressLine);
