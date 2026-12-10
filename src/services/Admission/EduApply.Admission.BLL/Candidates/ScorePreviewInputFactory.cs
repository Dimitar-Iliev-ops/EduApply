using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Candidates;
public static class ScorePreviewInputFactory
{
    public static ApplicationScorePreviewInput Create(int applicationId,long revision,int classId,ScoreFormula formula,IReadOnlyList<ExamResultResponse> results)
    {
        var required=formula.Components.Select(x=>x.SubjectId).ToArray();
        if(formula.Components.Where(x=>x.IsRequired).Any(x=>!results.Any(r=>r.SubjectId==x.SubjectId))) throw new ApiFailureException(400,"missing_preview_input","Provide all required inputs before requesting a score preview.");
        return new(applicationId,revision,classId,formula.Id,formula.DefinitionId,formula.Version,formula.StrategyKey,results.Where(x=>required.Contains(x.SubjectId)).ToArray());
    }
}
