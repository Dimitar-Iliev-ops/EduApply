namespace EduApply.Admission.DAL.Configuration;
public sealed class ConfigurationConflictException : Exception
{
    public ConfigurationConflictException() : base("Configuration changed or violates a retained reference/unique constraint.") { }
}
