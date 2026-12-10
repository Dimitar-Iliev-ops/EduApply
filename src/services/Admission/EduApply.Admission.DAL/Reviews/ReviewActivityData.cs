namespace EduApply.Admission.DAL.Reviews;
public sealed record ReviewActivityData(int ReviewId,int ApplicationId,long RegistrationNumber,string ReviewerId,ReviewStatus Status,ReviewDecision? Decision,DateTimeOffset OccurredUtc);
