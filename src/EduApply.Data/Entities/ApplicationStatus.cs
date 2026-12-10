using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public enum ApplicationStatus { Draft, Submitted, Returned, Approved, Rejected }
