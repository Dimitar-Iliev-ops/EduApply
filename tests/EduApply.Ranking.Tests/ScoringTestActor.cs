using EduApply.ServiceDefaults.Security;
namespace EduApply.Ranking.Tests;
public sealed class ScoringTestActor(bool permitted=true) : IRequestActor
{
    public string SubjectId=>"unit-scoped-service";
    public void RequireRole(string role)=>throw new ApiFailureException(403,"denied","Business roles are not service credentials.");
    public void RequireScope(string scope) {if(!permitted||scope!="ranking.scores.preview") throw new ApiFailureException(403,"denied","Missing service scope.");}
}
