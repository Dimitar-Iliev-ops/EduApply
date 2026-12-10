namespace EduApply.Admission.BLL.Candidates;
public sealed record CandidateProfileResponse(int Id, string SubjectId, string FirstName, string LastName, string Email, string? PhoneNumber, DateOnly? DateOfBirth, string City, string AddressLine, string RowVersion);
