using EduApply.Identity.DAL;
using Microsoft.EntityFrameworkCore;
namespace EduApply.Identity.Tests;
public sealed class IdentityBoundaryTests
{
    [Fact]
    public void IdentityModelDoesNotOwnAdmissionData()
    {
        using var db = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer("Server=unused;Database=Identity;Integrated Security=true").Options);
        var names = db.Model.GetEntityTypes().Select(x => x.ClrType.Name).ToArray();
        Assert.Contains("ApplicationUser", names);
        Assert.DoesNotContain(names, name => name == "CandidateAdmissionProfile" || name is "Application" or "RankingResult");
    }
}
