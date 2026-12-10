using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
namespace EduApply.ServiceDefaults.Security;

public sealed class ApiSecurityOperationTransformer(IAuthorizationPolicyProvider policies) : IOpenApiOperationTransformer
{
    public async Task TransformAsync(OpenApiOperation operation,OpenApiOperationTransformerContext context,CancellationToken ct)
    {
        var metadata=context.Description.ActionDescriptor.EndpointMetadata;
        if(metadata.OfType<IAllowAnonymous>().Any()) return;
        var requirements=metadata.OfType<IAuthorizeData>().ToArray();
        if(requirements.Length==0) return;
        var serviceCredential=false;
        foreach(var requirement in requirements)
        {
            ct.ThrowIfCancellationRequested();
            var policy=string.IsNullOrEmpty(requirement.Policy)?null:await policies.GetPolicyAsync(requirement.Policy);
            serviceCredential|=policy?.AuthenticationSchemes.Contains(InternalCredentialHandler.SchemeName)==true
                ||requirement.AuthenticationSchemes?.Split(',').Select(x=>x.Trim()).Contains(InternalCredentialHandler.SchemeName)==true;
        }
        if(context.Document is not {} document) return;
        var name=serviceCredential?"InternalService":"Bearer";
        document.Components??=new();
        document.Components.SecuritySchemes??=new Dictionary<string,IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes.TryAdd(name,new OpenApiSecurityScheme
        {
            Type=SecuritySchemeType.Http,Scheme="bearer",BearerFormat=serviceCredential?"Opaque credential":"JWT",
            Description=serviceCredential?"Scoped service credential; direct internal HTTPS only. Public gateways reject internal paths.":"Paste the access JWT from login without a Bearer prefix. No credentials are prefilled."
        });
        operation.Security??=[];
        operation.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(name,document)]=[] });
    }
}
