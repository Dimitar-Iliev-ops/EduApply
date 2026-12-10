using EduApply.Admission.DAL.Configuration;
namespace EduApply.Admission.DAL.Applications;
public sealed class ExamResult
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    public int SubjectId { get; set; }
    public ExamSubject Subject { get; set; } = null!;
    public decimal Score { get; set; }
}
