using EduApply.Admission.BLL.Candidates;
using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Reviews;
public interface ICommissionReviews
{
    Task<PageResponse<CommissionQueueItemResponse>> QueueAsync(CommissionQueueRequest request,CancellationToken ct);
    Task<IReadOnlyList<ReviewScopeResponse>> ScopeOptionsAsync(CancellationToken ct);
    Task<CommissionDashboardResponse> DashboardAsync(CommissionDashboardRequest request,CancellationToken ct);
    Task<ReviewDetailsResponse> GetAsync(int id,CancellationToken ct);
    Task<ReviewDetailsResponse> StartAsync(int id,StartReviewRequest request,CancellationToken ct);
    Task<ReviewDetailsResponse> ApproveAsync(int id,ApproveReviewRequest request,CancellationToken ct);
    Task<ReviewDetailsResponse> ReturnAsync(int id,ReturnReviewRequest request,CancellationToken ct);
    Task<IReadOnlyList<ApplicationReviewResponse>> ReviewsAsync(int id,CancellationToken ct);
    Task<DocumentContent> DocumentAsync(int id,Guid documentId,int? submissionRevision,CancellationToken ct);
}
