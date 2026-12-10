using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Administration;
public sealed class SchoolAdministrationService(SchoolConfigurationStore store, ConfigurationGuard guard) : ISchoolAdministrationService
{
    public async Task<PageResponse<SchoolResponse>> ListAsync(ConfigurationListRequest query, CancellationToken ct)
    { guard.Administrator(); return ConfigurationGuard.Page(await store.ListAsync(guard.Query(query,"schools"),ct),query,ConfigurationResponses.School); }
    public async Task<SchoolResponse> GetAsync(int id, CancellationToken ct)
    { guard.Administrator(); return ConfigurationResponses.School(ConfigurationGuard.Found(await store.FindAsync(id,ct))); }
    public async Task<SchoolResponse> CreateAsync(CreateSchoolRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Create","School",request, () =>
        { var school = new School(); Apply(school,request); store.Add(school); return Task.FromResult(school); },x=>x.Id,ct);
        return ConfigurationResponses.School(value);
    }
    public async Task<SchoolResponse> UpdateAsync(int id, UpdateSchoolRequest request, CancellationToken ct)
    {
        var value = await guard.WriteAsync("Update","School",request, async () =>
        {
            var school = ConfigurationGuard.Found(await store.FindAsync(id,ct)); ConfigurationGuard.Revision(school.RowVersion,request.RowVersion);
            if (await store.HasLockedClassesAsync(id,ct)) throw new ApiFailureException(409,"school_in_use","A locked campaign retains this school's configuration.");
            if (!request.IsActive && await store.HasActiveProgramsAsync(id,ct)) throw new ApiFailureException(409,"school_in_use","Deactivate dependent programs/classes first.");
            Apply(school,request); return school;
        },x=>x.Id,ct);
        return ConfigurationResponses.School(value);
    }
    private static void Apply(School value, CreateSchoolRequest request)
    { value.Code=ConfigurationGuard.Code(request.Code); value.Name=ConfigurationGuard.Name(request.Name); value.City=ConfigurationGuard.Name(request.City); value.Description=request.Description?.Trim() ?? ""; value.IsActive=request.IsActive; }
}
