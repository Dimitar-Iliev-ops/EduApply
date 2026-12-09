using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace EduApply.Identity.DAL;
public sealed class IdentityDesignTimeFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("EDUAPPLY_IDENTITY_CONNECTION")
            ?? "Server=localhost;Database=IdentityDb;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=3";
        return new(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(connection).Options);
    }
}
