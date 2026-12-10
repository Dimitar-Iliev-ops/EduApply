namespace EduApply.Admission.BLL.Reviews;
public sealed record ReviewActivityResponse(int ReviewId,int ApplicationId,long RegistrationNumber,string ReviewerId,string Status,string? Decision,DateTimeOffset OccurredUtc);
