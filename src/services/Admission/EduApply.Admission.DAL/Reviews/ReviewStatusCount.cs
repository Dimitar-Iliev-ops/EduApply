using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.DAL.Reviews;
public sealed record ReviewStatusCount(ApplicationStatus Status,long Count);
