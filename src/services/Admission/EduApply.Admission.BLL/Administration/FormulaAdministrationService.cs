using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class FormulaAdministrationService(FormulaConfigurationStore store, SubjectConfigurationStore subjects, ConfigurationGuard guard) : IFormulaAdministrationService
{
    public async Task<PageResponse<FormulaResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"formulas"),ct),query,ConfigurationResponses.Formula); }
    public async Task<FormulaResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return ConfigurationResponses.Formula(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<FormulaResponse> CreateAsync(CreateFormulaRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("CreateVersion","ScoreFormula",request,async ()=>
        { var formula=new ScoreFormula(); await ApplyAsync(formula,request,ct); store.Add(formula); return formula; },x=>x.Id,ct);
        return ConfigurationResponses.Formula(value);
    }
    public async Task<FormulaResponse> UpdateAsync(int id, UpdateFormulaRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("CreateVersion","ScoreFormula",request,async ()=>
        {
            var previous=ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(previous.RowVersion,request.RowVersion);
            if (previous.Version != await store.LatestVersionAsync(previous.DefinitionId,ct) || previous.Version == int.MaxValue)
                throw new ApiFailureException(409,"formula_version_conflict","Create the next version from the latest definition version.");
            var next=new ScoreFormula { DefinitionId=previous.DefinitionId, Version=previous.Version+1 };
            await ApplyAsync(next,request,ct); store.Add(next); return next;
        },x=>x.Id,ct);
        return ConfigurationResponses.Formula(value);
    }
    public async Task<FormulaResponse> SetStatusAsync(int id, FormulaStatusRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("SetStatus","ScoreFormula",request,async ()=>
        {
            var formula=ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(formula.RowVersion,request.RowVersion);
            if (!request.IsActive && await store.HasActiveClassesAsync(id,ct)) throw new ApiFailureException(409,"formula_in_use","Active classes still use this formula version.");
            if (request.IsActive && formula.Components.Any(c=>!c.Subject.IsActive)) throw new ApiFailureException(409,"inactive_subject","Reactivate required subjects first.");
            formula.IsActive=request.IsActive; return formula;
        },x=>x.Id,ct);
        return ConfigurationResponses.Formula(value);
    }
    private async Task ApplyAsync(ScoreFormula value, CreateFormulaRequest request, CancellationToken ct)
    {
        if (request.StrategyKey is not ("WeightedExams" or "NormalizedWeightedExams") || request.RoundingMode is not ("ToEven" or "AwayFromZero"))
            throw new ApiFailureException(400,"invalid_formula_schema","Use a supported strategy and rounding mode.");
        if (request.Components.Any(x=>x is null)) throw new ApiFailureException(400,"invalid_formula_input","Formula components cannot be null.");
        ConfigurationGuard.Decimal(request.MaximumScore);
        if (request.Components.Select(x=>x.SubjectId).Distinct().Count()!=request.Components.Count)
            throw new ApiFailureException(400,"duplicate_formula_input","Each subject may appear once per formula version.");
        value.Name=ConfigurationGuard.Name(request.Name); value.Description=request.Description?.Trim() ?? ""; value.StrategyKey=request.StrategyKey;
        value.MaximumScore=request.MaximumScore; value.DecimalPlaces=request.DecimalPlaces; value.RoundingMode=request.RoundingMode; value.IsActive=request.IsActive;
        for (var index=0; index<request.Components.Count; index++)
        {
            var input=request.Components[index]; ConfigurationGuard.Validate(input); ConfigurationGuard.Decimal(input.Coefficient);
            if (!input.IsRequired) throw new ApiFailureException(400,"optional_input_unsupported","All configured formula inputs are required.");
            var subject=ConfigurationGuard.Found(await subjects.FindAsync(input.SubjectId,ct));
            if (!subject.IsActive) throw new ApiFailureException(400,"inactive_subject","New formula definitions require active subjects.");
            value.Components.Add(new ScoreFormulaComponent { SubjectId=subject.Id, Subject=subject, Sequence=index+1, Coefficient=input.Coefficient, IsRequired=true });
        }
    }
}
