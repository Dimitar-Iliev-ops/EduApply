using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Scoring;
public sealed class FormulaDefinitionBuilder(SubjectConfigurationStore subjects,IScoreCalculationClient client)
{
    public async Task PopulateAsync(ScoreFormula value,CreateFormulaRequest request,bool validate,CancellationToken ct)
    {
        ConfigurationGuard.Validate(request);ConfigurationGuard.Decimal(request.MaximumScore);
        if(request.Components.Any(x=>x is null)||request.Components.Select(x=>x.SubjectId).Distinct().Count()!=request.Components.Count) throw new ApiFailureException(400,"duplicate_formula_input","Use nonnull distinct subject components.");
        value.Name=ConfigurationGuard.Name(request.Name);value.Description=request.Description?.Trim()??"";value.StrategyKey=request.StrategyKey;value.StrategyVersion=request.StrategyVersion;value.PolicyVersion=request.PolicyVersion;
        value.MaximumScore=request.MaximumScore;value.DecimalPlaces=request.DecimalPlaces;value.RoundingMode=request.RoundingMode;value.IsActive=request.IsActive;value.EntranceSubjectId=request.EntranceSubjectId;value.MinimumEntranceScore=request.MinimumEntranceScore;
        foreach(var (input,index) in request.Components.Select((x,i)=>(x,i)))
        {
            ConfigurationGuard.Validate(input);ConfigurationGuard.Decimal(input.Coefficient);
            var subject=ConfigurationGuard.Found(await subjects.FindAsync(input.SubjectId,ct));
            if(!subject.IsActive) throw new ApiFailureException(400,"inactive_subject","New formula definitions require active subjects.");
            value.Components.Add(new() {SubjectId=subject.Id,Subject=subject,Sequence=index+1,Coefficient=input.Coefficient,IsRequired=input.IsRequired});
        }
        if(validate)
        {
            var result=await client.ValidateAsync(ScoreFormulaMapper.Definition(value,false),ct);
            if(!result.IsValid) throw new ApiFailureException(400,"invalid_formula_schema",string.Join(" ",result.Issues.Select(x=>x.Code+": "+x.Message)));
        }
    }
}
