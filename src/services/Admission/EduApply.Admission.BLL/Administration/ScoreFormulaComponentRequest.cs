using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Administration;
public sealed class ScoreFormulaComponentRequest
{
    [Range(1,int.MaxValue)] public int SubjectId { get; init; }
    [Range(typeof(decimal),"0.0001","100")] public decimal Coefficient { get; init; }
    public bool IsRequired { get; init; } = true;
}
