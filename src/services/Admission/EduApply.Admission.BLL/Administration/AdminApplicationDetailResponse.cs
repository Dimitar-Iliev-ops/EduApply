using EduApply.Admission.BLL.Candidates;

namespace EduApply.Admission.BLL.Administration;

public sealed record AdminApplicationDetailResponse(AdminApplicationResponse Application,
    IReadOnlyList<PreferenceResponse> Preferences, IReadOnlyList<string> DocumentCategories,
    IReadOnlyList<AdminApplicationEventResponse> History);
