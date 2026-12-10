using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.BLL.Candidates;
public static class ApplicationStateMachine
{
    public static bool Permits(ApplicationStatus from,ApplicationStatus to) => (from,to) is
        (ApplicationStatus.Draft,ApplicationStatus.Submitted) or
        (ApplicationStatus.Submitted,ApplicationStatus.UnderReview) or
        (ApplicationStatus.UnderReview,ApplicationStatus.Approved) or
        (ApplicationStatus.UnderReview,ApplicationStatus.ReturnedForCorrection) or
        (ApplicationStatus.ReturnedForCorrection,ApplicationStatus.Submitted);
}
