namespace EduApply.ServiceDefaults.Security;
public interface IRequestActor
{
    string SubjectId { get; }
    void RequireRole(string role);
    void RequireScope(string scope);
}
