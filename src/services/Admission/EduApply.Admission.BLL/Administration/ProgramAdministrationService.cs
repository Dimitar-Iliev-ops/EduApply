using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class ProgramAdministrationService(ProgramConfigurationStore store, SchoolConfigurationStore schools, ConfigurationGuard guard) : IProgramAdministrationService
{
    public async Task<PageResponse<ProgramResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"programs"),ct),query,ConfigurationResponses.Program); }
    public async Task<ProgramResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return ConfigurationResponses.Program(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<ProgramResponse> CreateAsync(CreateProgramRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Create","EducationalProgram",request, async () =>
        { var program = new EducationalProgram(); await ApplyAsync(program,request,ct); store.Add(program); return program; },x=>x.Id,ct);
        return ConfigurationResponses.Program(value);
    }
    public async Task<ProgramResponse> UpdateAsync(int id, UpdateProgramRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Update","EducationalProgram",request, async () =>
        {
            var program = ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(program.RowVersion,request.RowVersion);
            if (await store.HasLockedClassesAsync(id,ct)) throw new ApiFailureException(409,"program_in_use","A locked campaign retains this program's configuration.");
            if (!request.IsActive && await store.HasActiveClassesAsync(id,ct)) throw new ApiFailureException(409,"program_in_use","Deactivate dependent classes first.");
            await ApplyAsync(program,request,ct); return program;
        },x=>x.Id,ct);
        return ConfigurationResponses.Program(value);
    }
    private async Task ApplyAsync(EducationalProgram value, CreateProgramRequest request, CancellationToken ct)
    {
        var school=ConfigurationGuard.Found(await schools.FindAsync(request.SchoolId,ct));
        if (request.IsActive && !school.IsActive) throw new ApiFailureException(400,"inactive_school","An active program requires an active school.");
        value.SchoolId=school.Id; value.Code=ConfigurationGuard.Code(request.Code); value.Name=ConfigurationGuard.Name(request.Name);
        value.Description=request.Description?.Trim() ?? ""; value.Specialty=request.Specialty?.Trim() ?? ""; value.StudyProfile=request.StudyProfile?.Trim() ?? ""; value.IsActive=request.IsActive;
    }
}
