using EduApply.Identity.BLL;
using EduApply.Identity.BLL.Communication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace EduApply.Integration.Tests;
public sealed class TransportConfigurationTests
{
    [Theory]
    [InlineData(null,null)] [InlineData("http://admission.example/","test-only-token")]
    [InlineData("https://admission.example/",null)]
    public void MissingCredentialsOrInsecureOriginCannotResolveAnInternalClient(string? origin,string? token)
    {
        var configuration=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["InternalApis:Admission:BaseAddress"]=origin,["InternalApis:Admission:BearerToken"]=token }).Build();
        var services=new ServiceCollection();services.AddLogging();services.AddIdentityBusiness(configuration);
        using var provider=services.BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(()=>provider.GetRequiredService<ICandidateProfileProvisioningClient>());
    }
}
