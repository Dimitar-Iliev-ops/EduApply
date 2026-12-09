using System.ComponentModel.DataAnnotations;
namespace EduApply.Admission.BLL.Communication;
public sealed record ScorePreviewResponse(decimal Score, string FormulaVersion);
