using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class StageSchedule(TimeProvider time)
{
    public static void Validate(AdmissionStage stage)
    {
        var dates = new[] { stage.ApplicationsOpenUtc, stage.ApplicationsCloseUtc, stage.ReviewOpenUtc,
            stage.CorrectionDeadlineUtc, stage.ReviewCloseUtc, stage.RankingAvailableUtc, stage.PublicationNotBeforeUtc };
        if (dates.Any(x => x.Offset != TimeSpan.Zero || x.Year is < 2000 or > 2200)
            || !(dates[0] < dates[1] && dates[1] <= dates[2] && dates[2] < dates[3] && dates[3] <= dates[4] && dates[4] <= dates[5] && dates[5] <= dates[6]))
            throw new ApiFailureException(400, "invalid_stage_dates", "Use explicit UTC dates: application open < close <= review open < correction deadline <= review close <= ranking availability <= publication timing.");
    }
    public StageWindowResponse Window(AdmissionStage stage, bool campaignActive = true)
    {
        if (!campaignActive) return new("Inactive", false, false, false, false, false);
        var now = time.GetUtcNow();
        var submit = now >= stage.ApplicationsOpenUtc && now < stage.ApplicationsCloseUtc;
        var review = now >= stage.ReviewOpenUtc && now < stage.ReviewCloseUtc;
        var correct = now >= stage.ReviewOpenUtc && now < stage.CorrectionDeadlineUtc;
        var rank = now >= stage.RankingAvailableUtc;
        var publish = now >= stage.PublicationNotBeforeUtc;
        var state = now < stage.ApplicationsOpenUtc ? "Scheduled" : submit ? "ApplicationsOpen"
            : now < stage.ReviewOpenUtc ? "AwaitingReview" : review ? "ReviewOpen" : !rank ? "AwaitingRanking" : !publish ? "RankingAvailable" : "PublicationTimeReached";
        return new(state, submit, correct, review, rank, publish);
    }
}
