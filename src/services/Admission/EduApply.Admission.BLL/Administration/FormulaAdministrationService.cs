using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class FormulaAdministrationService(FormulaConfigurationStore store, Scoring.FormulaDefinitionBuilder definitions, ConfigurationGuard guard) : IFormulaAdministrationService
{
    public async Task<PageResponse<FormulaResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"formulas"),ct),query,ConfigurationResponses.Formula); }
    public async Task<FormulaResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return ConfigurationResponses.Formula(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<FormulaResponse> CreateAsync(CreateFormulaRequest request, CancellationToken ct)
    {
        var value=await guard.WriteAsync("CreateVersion","ScoreFormula",request,async ()=>
        { var formula=new ScoreFormula(); await definitions.PopulateAsync(formula,request,true,ct); store.Add(formula); return formula; },x=>x.Id,ct);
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
            await definitions.PopulateAsync(next,request,true,ct); store.Add(next); return next;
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
}
