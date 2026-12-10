using EduApply.Admission.BLL.Candidates;
using EduApply.Admission.DAL.Applications;
namespace EduApply.Admission.Tests;
public sealed class ApplicationStateMachineTests
{
    [Fact]
    public void ApprovalRequiresReviewAndCorrectionRequiresFreshSubmission()
    {
        Assert.True(ApplicationStateMachine.Permits(ApplicationStatus.Draft,ApplicationStatus.Submitted));
        Assert.True(ApplicationStateMachine.Permits(ApplicationStatus.Submitted,ApplicationStatus.UnderReview));
        Assert.True(ApplicationStateMachine.Permits(ApplicationStatus.UnderReview,ApplicationStatus.Approved));
        Assert.True(ApplicationStateMachine.Permits(ApplicationStatus.UnderReview,ApplicationStatus.ReturnedForCorrection));
        Assert.True(ApplicationStateMachine.Permits(ApplicationStatus.ReturnedForCorrection,ApplicationStatus.Submitted));
        foreach(var status in Enum.GetValues<ApplicationStatus>())
        {
            Assert.False(ApplicationStateMachine.Permits(status,ApplicationStatus.Draft));
            Assert.False(ApplicationStateMachine.Permits(ApplicationStatus.Approved,status));
            Assert.False(ApplicationStateMachine.Permits(status,status));
        }
        Assert.False(ApplicationStateMachine.Permits(ApplicationStatus.Draft,ApplicationStatus.Approved));
        Assert.False(ApplicationStateMachine.Permits(ApplicationStatus.Submitted,ApplicationStatus.Approved));
        Assert.False(ApplicationStateMachine.Permits(ApplicationStatus.ReturnedForCorrection,ApplicationStatus.Approved));
    }
}
