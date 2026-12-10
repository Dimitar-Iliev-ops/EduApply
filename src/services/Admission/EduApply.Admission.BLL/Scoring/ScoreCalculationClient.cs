using System.Net.Http.Json;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Scoring;
public sealed class ScoreCalculationClient(HttpClient http) : IScoreCalculationClient
{
    public async Task<ScorePreviewBatchResponse> PreviewAsync(ScorePreviewBatchRequest request,CancellationToken ct)
    {
        using var message=new HttpRequestMessage(HttpMethod.Post,"internal/v1/score-previews") {Content=JsonContent.Create(request)};
        var response=await Send<ScorePreviewBatchResponse>(message,ct);
        if(response.Results is null||response.Results.Count!=request.Items.Count) throw Inconsistent();
        for(var i=0;i<request.Items.Count;i++)
        {
            var actual=response.Results[i];var expected=request.Items[i];
            if(actual is null||actual.FormulaId!=expected.Formula.FormulaId||actual.DefinitionId!=expected.Formula.DefinitionId||actual.FormulaVersion!=expected.Formula.Version||actual.StrategyKey!=expected.Formula.StrategyKey||actual.StrategyVersion!=expected.Formula.StrategyVersion
                ||actual.ClassId!=expected.Context.ClassId||actual.ApplicationId!=expected.Context.ApplicationId||actual.ApplicationRevision!=expected.Context.ApplicationRevision||actual.SubmissionRevision!=expected.Context.SubmissionRevision)
                throw Inconsistent();
        }
        return response;
    }
    public async Task<FormulaValidationResult> ValidateAsync(ScoreFormulaDefinition request,CancellationToken ct)
    {using var message=new HttpRequestMessage(HttpMethod.Post,"internal/v1/score-formulas/validate") {Content=JsonContent.Create(request)};return await Send<FormulaValidationResult>(message,ct);}
    public async Task<IReadOnlyList<ScoreStrategyDescriptor>> StrategiesAsync(CancellationToken ct)
    {using var message=new HttpRequestMessage(HttpMethod.Get,"internal/v1/score-strategies");return await Send<List<ScoreStrategyDescriptor>>(message,ct);}
    private async Task<T> Send<T>(HttpRequestMessage request,CancellationToken ct)
    {
        try{return await InternalApiTransport.SendAsync<T>(http,request,ct);}
        catch(HttpRequestException) {throw new ApiFailureException(503,"scoring_unavailable","The scoring service is unavailable. No fallback score or unvalidated configuration was saved.");}
        catch(OperationCanceledException) when(!ct.IsCancellationRequested) {throw new ApiFailureException(503,"scoring_unavailable","The scoring service timed out.");}
        catch(System.Text.Json.JsonException) {throw Inconsistent();}
    }
    private static ApiFailureException Inconsistent()=>new(502,"scoring_contract_mismatch","The scoring response did not match the requested formula/application revisions.");
}
