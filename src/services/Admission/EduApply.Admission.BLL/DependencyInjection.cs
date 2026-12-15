using EduApply.Admission.DAL.Administration;
using EduApply.Admission.BLL.Candidates;
using EduApply.Admission.DAL.Applications;
using EduApply.Admission.DAL.Documents;
using EduApply.Admission.DAL.Configuration;
using EduApply.Admission.BLL.Administration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using EduApply.ServiceDefaults;
using EduApply.Admission.BLL.Communication;
using EduApply.Admission.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace EduApply.Admission.BLL;
public static class DependencyInjection
{
    public static Task MigrateAdmissionDatabaseAsync(this IServiceProvider provider, IConfiguration configuration, CancellationToken cancellationToken) =>
        DatabaseInitializer.InitializeAsync(configuration, cancellationToken);

    public static IServiceCollection AddAdmissionBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAdmissionPersistence(configuration);
        services.AddScoped<EduApply.Admission.DAL.Ranking.RankingSourceStore>();
        services.AddScoped<RankingInputs.IRankingSourceSnapshots,RankingInputs.RankingSourceSnapshots>();
        services.AddScoped<Scoring.FormulaDefinitionBuilder>();
        services.AddScoped<Scoring.IScoringPreviews,Scoring.ScoringPreviews>();
        services.AddInternalClient<Scoring.IScoreCalculationClient,Scoring.ScoreCalculationClient>(configuration,"Ranking");
        services.AddOptions<DocumentStorageOptions>().Bind(configuration.GetSection("Documents"));
        services.AddScoped<IProtectedDocumentStorage,FileProtectedDocumentStorage>();
        services.AddScoped<CandidateApplicationStore>();
        services.AddScoped<CandidateAccess>();
        services.AddScoped<ApplicationCompleteness>();
        services.AddScoped<ProtectedDocumentReader>();
        services.AddScoped<EduApply.Admission.DAL.Reviews.CommissionReviewStore>();
        services.AddScoped<Reviews.ReviewAccess>();
        services.AddScoped<Reviews.SubmissionEvidence>();
        services.AddScoped<Reviews.ICommissionReviews,Reviews.CommissionReviews>();
        services.AddScoped<Reviews.IRankingEligibility,Reviews.RankingEligibility>();
        services.AddScoped<ICandidateProfileManagement,CandidateProfileManagement>();
        services.AddScoped<ICandidateApplications,CandidateApplications>();
        services.AddScoped<ICandidateDocuments,CandidateDocuments>();
        services.AddScoped<DocumentStorageReconciler>();
        services.AddHostedService<DocumentStorageWorker>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ConfigurationUnitOfWork>();
        services.AddScoped<ConfigurationGuard>();
        services.AddScoped<AdminAdmissionReadStore>();
        services.AddScoped<IAdminAdmissionReports, AdminAdmissionReports>();
        services.AddScoped<StageSchedule>();
        services.AddScoped<PublicCatalogStore>();
        services.AddScoped<Catalog.IPublicAdmissionCatalog, Catalog.PublicAdmissionCatalog>();
        services.AddScoped<CampaignConfigurationStore>();
        services.AddScoped<StageConfigurationStore>();
        services.AddScoped<SchoolConfigurationStore>();
        services.AddScoped<ProgramConfigurationStore>();
        services.AddScoped<ClassConfigurationStore>();
        services.AddScoped<SubjectConfigurationStore>();
        services.AddScoped<FormulaConfigurationStore>();
        services.AddScoped<ICampaignAdministrationService, CampaignAdministrationService>();
        services.AddScoped<IStageAdministrationService, StageAdministrationService>();
        services.AddScoped<ISchoolAdministrationService, SchoolAdministrationService>();
        services.AddScoped<IProgramAdministrationService, ProgramAdministrationService>();
        services.AddScoped<IClassAdministrationService, ClassAdministrationService>();
        services.AddScoped<ISubjectAdministrationService, SubjectAdministrationService>();
        services.AddScoped<IFormulaAdministrationService, FormulaAdministrationService>();

        services.AddScoped<CandidateProfileStore>();
        services.AddScoped<Profiles.ICandidateProfileService, Profiles.CandidateProfileService>();
        services.AddScoped<DemoCatalogReader>();
        services.AddScoped<ICampaignCatalogService, CampaignCatalogService>();
        services.AddInternalClient<IIdentityLookupClient, IdentityLookupClient>(configuration, "Identity");
        services.AddInternalClient<IRankingResultsClient, RankingResultsClient>(configuration, "Ranking");
        return services;
    }
}
