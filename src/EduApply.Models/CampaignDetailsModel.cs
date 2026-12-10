namespace EduApply.Models;

public sealed record CampaignDetailsModel(string Name, IReadOnlyList<SchoolClassModel> Classes, IReadOnlyList<StageModel> Stages);
