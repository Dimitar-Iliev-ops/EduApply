using System.ComponentModel.DataAnnotations;
using EduApply.Admission.BLL.Administration;
using EduApply.Admission.BLL.Candidates;
namespace EduApply.Admission.BLL.Scoring;
public sealed class AdminFormulaPreviewRequest
{
    [Required] public CreateFormulaRequest Formula {get;init;}=new();
    [Range(1,int.MaxValue)] public int Version {get;init;}=1;
    [Required,MaxLength(3300)] public List<ExamResultRequest> Results {get;init;}=[];
}
