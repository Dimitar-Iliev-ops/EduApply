namespace EduApply.Admission.DAL.Configuration;
public sealed record ConfigurationPage<T>(IReadOnlyList<T> Items, long Total);
