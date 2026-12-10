using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EduApply.Data.Entities;

public enum DocumentStatus { Pending, Approved, Returned, Rejected }
