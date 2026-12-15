using System.Text.Json;
using EduApply.Admission.DAL.Reviews;
namespace EduApply.Admission.BLL.Reviews;
internal static class ReviewResponses
{
    public static ApplicationReviewResponse Review(ApplicationReview x)=>new(x.Id,x.ApplicationId,x.SubmissionRevision,x.ReviewerId,x.Status.ToString(),x.Decision?.ToString(),x.Comment,x.StartedUtc,x.CompletedUtc,Convert.ToBase64String(x.RowVersion));
    public static CommissionQueueItemResponse Queue(ReviewQueueRow x)
    {
        using var snapshot = JsonDocument.Parse(x.SubmissionPayloadJson);
        var documentCount = snapshot.RootElement.GetProperty("Documents").GetArrayLength();
        return new(x.Id,x.RegistrationNumber,x.CampaignId,x.StageId,x.Status.ToString(),x.CandidateName,x.SubmittedUtc,x.Revision,x.SubmissionRevision,Convert.ToBase64String(x.RowVersion),x.ReviewerId,x.ReviewStatus?.ToString(),x.CampaignName,x.StageName,documentCount);
    }
}
