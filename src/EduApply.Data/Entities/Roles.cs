using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public static class Roles
{
    public const string Applicant = "Applicant";
    public const string Committee = "Committee";
    public const string Administrator = "Administrator";
    public static readonly string[] All = [Applicant, Committee, Administrator];
}
