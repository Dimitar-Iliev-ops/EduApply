using EduApply.ServiceDefaults;
namespace EduApply.Admission.BLL.Candidates;
public interface ICandidateApplications
{
    Task<PageResponse<ApplicationSummaryResponse>> MineAsync(PageRequest query,CancellationToken ct);
    Task<ApplicationResponse> CreateAsync(CreateApplicationRequest request,CancellationToken ct);
    Task<ApplicationResponse> GetAsync(int id,CancellationToken ct);
    Task<ApplicationResponse> UpdateAsync(int id,UpdateApplicationRequest request,CancellationToken ct);
    Task<ApplicationResponse> ResultsAsync(int id,ReplaceExamResultsRequest request,CancellationToken ct);
    Task<ApplicationResponse> PreferencesAsync(int id,ReplacePreferencesRequest request,CancellationToken ct);
    Task<IReadOnlyList<HistoryResponse>> HistoryAsync(int id,CancellationToken ct);
    Task<ApplicationValidationResponse> ValidationAsync(int id,CancellationToken ct);
    Task<ApplicationResponse> SubmitAsync(int id,SubmitApplicationRequest request,bool resubmit,CancellationToken ct);
    Task<IReadOnlyList<EduApply.Admission.BLL.Reviews.ApplicationReviewResponse>> ReviewsAsync(int id,CancellationToken ct);
    Task<ApplicationScorePreviewInput> PreviewInputAsync(int id,int classId,CancellationToken ct);
}
