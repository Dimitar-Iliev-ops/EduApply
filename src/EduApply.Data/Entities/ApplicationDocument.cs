using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public sealed class ApplicationDocument
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public Application Application { get; set; } = null!;
    [MaxLength(255)] public string OriginalName { get; set; } = "";
    [MaxLength(255)] public string StorageKey { get; set; } = "";
    public DocumentStatus Status { get; set; }
    [MaxLength(1000)] public string? ReviewComment { get; set; }
}
