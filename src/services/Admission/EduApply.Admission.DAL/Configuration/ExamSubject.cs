namespace EduApply.Admission.DAL.Configuration;

public sealed class ExamSubject
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal MinimumScore { get; set; }
    public decimal MaximumScore { get; set; }
    public ResultType ResultType { get; set; }
    public bool IsActive { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
}
