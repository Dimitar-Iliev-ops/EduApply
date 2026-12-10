using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using EduApply.Identity.API;
using EduApply.Admission.API;
using EduApply.Ranking.API;
using EduApply.Identity.BLL.Initialization;
using EduApply.Identity.DAL;
using EduApply.Admission.DAL;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
namespace EduApply.Integration.Tests;

public class AuthenticationFixture : IAsyncLifetime
{
    public WebApplicationFactory<IdentityApiMarker> Identity { get; private set; } = null!;
    public WebApplicationFactory<AdmissionApiMarker> Admission { get; private set; } = null!;
    public WebApplicationFactory<RankingApiMarker> Ranking { get; private set; } = null!;
    public string IdentityConnection { get; private set; } = "";
    public string AdmissionConnection { get; private set; } = "";
    public string RankingConnection {get;private set;}="";
    protected virtual bool EnableRankingPersistence=>false;
    public string SnapshotToken {get;}=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public string? SnapshotFault {get;set;}
    public bool CorruptRankingResult {get;set;}
    public TaskCompletionSource SnapshotEntered {get;set;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseSnapshot {get;set;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public string Outbox { get; } = Path.Combine(Path.GetTempPath(), "EduApplyPhase04_" + Guid.NewGuid().ToString("N"));
    public string InternalToken { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public string ScoringToken {get;}=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public string EligibilityToken {get;}=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public string LookupToken { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public RSA Key { get; } = RSA.Create(3072);
    public string Documents { get; } = Path.Combine(Path.GetTempPath(),"EduApplyDocuments_"+Guid.NewGuid().ToString("N"));
    public TestTimeProvider AdmissionClock { get; } = new();
    public bool ScoringUnavailable {get;set;}
    public bool AdmissionUnavailable { get; set; }
    private readonly string suffix = Guid.NewGuid().ToString("N");
    private readonly List<string> databases = [];
    private X509Certificate2 certificate = null!;
    public string CertificatePin => Convert.ToHexString(SHA256.HashData(certificate.RawData));
    public async Task InitializeAsync()
    {
        var source = Environment.GetEnvironmentVariable("EDUAPPLY_TEST_SQL_SERVER");
        if (string.IsNullOrWhiteSpace(source)) return;
        using var tlsKey = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", tlsKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder(); san.AddDnsName("localhost"); san.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(san.Build());
        using var generated = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddDays(1));
        certificate = X509CertificateLoader.LoadPkcs12(generated.Export(X509ContentType.Pfx), null);
        IdentityConnection = Connection(source, "Identity"); AdmissionConnection = Connection(source, "Admission");
        if(EnableRankingPersistence) {RankingConnection=Connection(source,"Ranking");await using var ranking=new EduApply.Ranking.DAL.RankingDbContext(new DbContextOptionsBuilder<EduApply.Ranking.DAL.RankingDbContext>().UseSqlServer(RankingConnection).Options);await ranking.Database.MigrateAsync();}
        await using (var db = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(IdentityConnection).Options)) await db.Database.MigrateAsync();
        await using (var db = new AdmissionDbContext(new DbContextOptionsBuilder<AdmissionDbContext>().UseSqlServer(AdmissionConnection).Options)) await db.Database.MigrateAsync();
        Admission = Host<AdmissionApiMarker>(new()
        {
            ["Database:ConnectionString"] = AdmissionConnection,
            ["Documents:RootPath"] = Documents,
            ["InternalApis:Ranking:BaseAddress"] = "https://localhost/",
            ["InternalApis:Ranking:BearerToken"] = ScoringToken,
            ["InternalApis:Identity:BaseAddress"] = "https://localhost/",
            ["InternalApis:Identity:BearerToken"] = LookupToken,
            ["InternalAuthentication:Credentials:0:ClientId"] = "identity",
            ["InternalAuthentication:Credentials:0:Sha256"] = Hash(InternalToken),
            ["InternalAuthentication:Credentials:0:Scopes:0"] = "admission.profiles.provision",
            ["InternalAuthentication:Credentials:1:ClientId"] = "ranking",
            ["InternalAuthentication:Credentials:1:Sha256"] = Hash(EligibilityToken),
            ["InternalAuthentication:Credentials:1:Scopes:0"] = "admission.eligibility.read",
            ["InternalAuthentication:Credentials:2:ClientId"]="ranking",
            ["InternalAuthentication:Credentials:2:Sha256"]=Hash(SnapshotToken),
            ["InternalAuthentication:Credentials:2:Scopes:0"]="admission.ranking.snapshot",
            ["InternalApis:SessionValidation:BaseAddress"] = "https://localhost/",
            ["InternalApis:SessionValidation:BearerToken"] = LookupToken
        }, services =>
        {
            services.AddSingleton<TimeProvider>(AdmissionClock);
            services.AddHttpClient<EduApply.Admission.BLL.Scoring.IScoreCalculationClient,EduApply.Admission.BLL.Scoring.ScoreCalculationClient>().ConfigurePrimaryHttpMessageHandler(()=>new ScoringTransport(this,Ranking.Server.CreateHandler()));
            services.AddHttpClient<EduApply.Admission.BLL.Communication.IIdentityLookupClient,EduApply.Admission.BLL.Communication.IdentityLookupClient>().ConfigurePrimaryHttpMessageHandler(()=>Identity.Server.CreateHandler());
            services.AddHttpClient<EduApply.ServiceDefaults.Security.IAccessSessionValidator, EduApply.ServiceDefaults.Security.RemoteSessionValidator>()
                .ConfigurePrimaryHttpMessageHandler(() => Identity.Server.CreateHandler());
        });
        _ = Admission.CreateClient();
        Identity = Host<IdentityApiMarker>(new()
        {
            ["Database:ConnectionString"] = IdentityConnection,
            ["DevelopmentAccounts:Administrator:Email"] = "admin@example.test",
            ["DevelopmentAccounts:Administrator:Password"] = "Synthetic-Admin-Password123!",
            ["Signing:PrivateKeyBase64"] = Convert.ToBase64String(Key.ExportPkcs8PrivateKey()),
            ["InternalApis:Admission:BaseAddress"] = "https://localhost/",
            ["InternalApis:Admission:BearerToken"] = InternalToken,
            ["PasswordReset:DevelopmentOutbox"] = Outbox,
            ["InternalAuthentication:Credentials:0:ClientId"] = "admission",
            ["InternalAuthentication:Credentials:0:Sha256"] = Hash(LookupToken),
            ["InternalAuthentication:Credentials:0:Scopes:0"] = "identity.sessions.read",
            ["InternalAuthentication:Credentials:0:Scopes:1"] = "identity.users.lookup"
        }, services => services.AddHttpClient<EduApply.Identity.BLL.Communication.ICandidateProfileProvisioningClient,
            EduApply.Identity.BLL.Communication.CandidateProfileProvisioningClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new ProvisioningTransport(this, Admission.Server.CreateHandler())));
        _ = Identity.CreateClient();
        using (var scope = Identity.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<IdentityInitialization>().InitializeAsync(CancellationToken.None);
        Ranking = Host<RankingApiMarker>(new()
        {
            ["Database:ConnectionString"] = RankingConnection,
            ["InternalApis:Snapshots:BaseAddress"]="https://localhost/",
            ["InternalApis:Snapshots:BearerToken"]=SnapshotToken,
            ["InternalAuthentication:Credentials:0:ClientId"] = "admission",
            ["InternalAuthentication:Credentials:0:Sha256"] = Hash(ScoringToken),
            ["InternalAuthentication:Credentials:0:Scopes:0"] = "ranking.scores.preview",
            ["InternalApis:Admission:BaseAddress"] = "https://localhost/",
            ["InternalApis:Admission:BearerToken"] = EligibilityToken,
            ["InternalApis:SessionValidation:BaseAddress"] = "https://localhost/",
            ["InternalApis:SessionValidation:BearerToken"] = LookupToken
        }, services => {
            services.AddSingleton<TimeProvider>(AdmissionClock);
            services.AddScoped<EduApply.Ranking.BLL.Execution.IRankingEngine>(sp=>new RankingFaultEngine(this,new EduApply.Ranking.BLL.Execution.DeferredAcceptanceEngine(sp.GetRequiredService<EduApply.Ranking.BLL.Scoring.IScoreCalculationService>(),sp.GetRequiredService<EduApply.Ranking.BLL.Execution.RankingPriorityComparer>())));
            services.AddHttpClient<EduApply.Ranking.BLL.RankingInputs.IRankingSnapshotClient,EduApply.Ranking.BLL.RankingInputs.RankingSnapshotClient>().ConfigurePrimaryHttpMessageHandler(()=>new SnapshotTransport(this,Admission.Server.CreateHandler()));
            services.AddHttpClient<EduApply.ServiceDefaults.Security.IAccessSessionValidator,EduApply.ServiceDefaults.Security.RemoteSessionValidator>().ConfigurePrimaryHttpMessageHandler(()=>Identity.Server.CreateHandler());
            services.AddHttpClient<EduApply.Ranking.BLL.Communication.IAdmissionEligibilityClient,EduApply.Ranking.BLL.Communication.AdmissionEligibilityClient>().ConfigurePrimaryHttpMessageHandler(()=>Admission.Server.CreateHandler());
        });
    }
    private string Connection(string source, string owner)
    {
        var connection = new SqlConnectionStringBuilder(source) { InitialCatalog = "EduApplyPhase04_" + owner + "_" + suffix }.ConnectionString;
        databases.Add(connection); return connection;
    }
    private WebApplicationFactory<T> Host<T>(Dictionary<string,string?> values, Action<IServiceCollection>? services = null) where T:class
    {
        values["Authentication:Issuer"] = "EduApply.Tests"; values["Authentication:Audience"] = "EduApply.Tests.Api";
        values["Authentication:PublicKeyBase64"] = Convert.ToBase64String(Key.ExportSubjectPublicKeyInfo());
        values["RateLimits:authentication"] = "10000"; values["RateLimits:password-reset"] = "10000";
        return new WebApplicationFactory<T>().WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .ConfigureLogging(logging => logging.ClearProviders())
            .ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(values))
            .ConfigureServices(collection =>
            {
                collection.AddControllers().AddApplicationPart(typeof(AuthenticationProbeController).Assembly);
                services?.Invoke(collection);
            }));
    }
    public HttpClient Browser() => Identity.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)));
    public static async Task CsrfAsync(HttpClient client)
    {
        using var response = await client.GetAsync("/api/auth/csrf");
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", json.RootElement.GetProperty("requestToken").GetString());
    }
    public static async Task<string> AccessAsync(HttpClient client, string email, string password)
    {
        client.DefaultRequestHeaders.Authorization = null;
        await CsrfAsync(client);
        using var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("accessToken").GetString()!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return token;
    }
    public async Task DisposeAsync()
    {
        if (Ranking is not null) await Ranking.DisposeAsync();
        if (Identity is not null) await Identity.DisposeAsync();
        if (Admission is not null) await Admission.DisposeAsync();
        foreach (var connection in databases)
        {
            var name = new SqlConnectionStringBuilder(connection).InitialCatalog;
            if (!name.StartsWith("EduApplyPhase04_", StringComparison.Ordinal) || !name.EndsWith(suffix, StringComparison.Ordinal)) throw new InvalidOperationException("Unsafe cleanup target.");
            await using var db = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlServer(connection).Options);
            await db.Database.EnsureDeletedAsync();
        }
        if (Directory.Exists(Outbox)) Directory.Delete(Outbox, true);
        if (Directory.Exists(Documents)) Directory.Delete(Documents,true);
        certificate?.Dispose(); Key.Dispose();
    }
}
