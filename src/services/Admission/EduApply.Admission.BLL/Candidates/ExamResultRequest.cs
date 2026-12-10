using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Candidates;
public sealed class ExamResultRequest
{
    [Range(1,int.MaxValue)] public int SubjectId { get; init; }
    [Range(typeof(decimal),"0","1000")] [System.Text.Json.Serialization.JsonRequired] public decimal Score { get; init; }
}
