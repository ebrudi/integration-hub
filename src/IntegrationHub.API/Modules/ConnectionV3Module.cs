using System.Security.Claims;
using IntegrationHub.Application.Protocols;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Application.Security;
using IntegrationHub.Domain;
using IntegrationHub.Infrastructure;
using IntegrationHub.Infrastructure.Protocols;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.API.Modules;

public static class ConnectionV3Module
{
    public static IServiceCollection AddProtocolModule(this IServiceCollection services,IConfiguration configuration)
    {
        services.AddSingleton(new ProtocolSettings(configuration["Protocols:HttpBase"]??"http://protocol-mock:8080",configuration["Protocols:Host"]??"protocol-mock",configuration.GetValue("Protocols:FtpPort",2121),configuration.GetValue("Protocols:SftpPort",2222),configuration["Protocols:SecretDirectory"]??"/run/protocol-secrets",configuration["Protocols:TrustDirectory"]??"/run/protocol-trust",configuration["Protocols:KeyDirectory"]??"/run/protocol-keys"));
        services.AddSingleton<ICredentialKeyProvider>(sp => new FileCredentialKeyProvider(sp.GetRequiredService<ProtocolSettings>().KeyDirectory));
        services.AddHttpClient<IProtocolService,ProtocolService>(c=>c.Timeout=Timeout.InfiniteTimeSpan).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseProxy=false});
        return services;
    }
    public static void MapProtocolEndpoints(this WebApplication app)
    {
        var group=app.MapGroup("/api/connectors").RequireAuthorization().RequireRateLimiting("api");
        group.MapGet("",(IProtocolService service)=>service.Profiles);
        group.MapGet("/{id}/wsdl",async(string id,IProtocolService service,CancellationToken ct)=>
        {
            try{return Results.Ok(await service.InspectWsdl(id,ct));}
            catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}
            catch(ConnectorCapacityException){return Results.Problem("Connector concurrency limit reached.",statusCode:429);}
            catch(Exception ex)when(ex is HttpRequestException or IOException or OperationCanceledException or System.Security.Cryptography.CryptographicException){return Results.Problem("Configured local WSDL is unavailable.",statusCode:502);}
        }).RequireAuthorization("Operate");
        group.MapPost("/{id}/execute",async(string id,ConnectorRequest request,IProtocolService service,HubDbContext db,ClaimsPrincipal actor,CancellationToken ct)=>
        {
            try
            {
                var result=await service.Execute(id,request,ct);
                db.Audit.Add(new AuditEntry{Actor=actor.Identity?.Name??"",Action="ConnectorExecute",Resource=id+":"+request.Operation+":"+result.StatusCode});await db.SaveChangesAsync(ct);
                return Results.Ok(result with{Body=WorkflowPayloadMask.Mask(result.Body)??""});
            }
            catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}
            catch(ConnectorCapacityException){return Results.Problem("Connector concurrency limit reached.",statusCode:429);}
            catch(Exception ex) when(ex is IOException or HttpRequestException or OperationCanceledException or Renci.SshNet.Common.SshException or System.Net.Sockets.SocketException or System.Security.Cryptography.CryptographicException)
            {
                db.Audit.Add(new AuditEntry{Actor=actor.Identity?.Name??"",Action="ConnectorFailure",Resource=id+":"+(request.Operation?.Length<=32?request.Operation:"invalid")});await db.SaveChangesAsync(CancellationToken.None);
                return Results.Problem("Configured local connector failed. Check availability, credentials, pinned host key and limits.",statusCode:502);
            }
        }).RequireAuthorization("Operate");
        group.MapGet("/history",async(HubDbContext db,CancellationToken ct)=>await db.Audit.AsNoTracking().Where(x=>x.Action=="ConnectorExecute"||x.Action=="ConnectorFailure").OrderByDescending(x=>x.At).Take(100).Select(x=>new{x.Id,x.At,x.Actor,x.Action,x.Resource}).ToListAsync(ct));
    }
}
