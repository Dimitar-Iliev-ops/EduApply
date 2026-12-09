using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace EduApply.Admission.DAL;
public sealed class AdmissionDesignTimeFactory : IDesignTimeDbContextFactory<AdmissionDbContext>
{
    public AdmissionDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("EDUAPPLY_ADMISSION_CONNECTION")
            ?? "Server=localhost;Database=AdmissionDb;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=3";
        return new(new DbContextOptionsBuilder<AdmissionDbContext>().UseSqlServer(connection).Options);
    }
}
