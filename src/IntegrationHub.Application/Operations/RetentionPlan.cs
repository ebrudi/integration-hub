using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace IntegrationHub.Application.Operations;

public sealed record RetentionPlan(Guid Id, string Actor, int RetentionDays, int BatchLimit, DateTimeOffset Cutoff, DateTimeOffset ExpiresAt, Guid[] MessageIds, Guid[] ExecutionIds);

/// <summary>Purpose-specific process-local approval signatures; restart invalidates pending approvals.</summary>
public sealed class RetentionPlanSigner : IDisposable
{
    private readonly byte[] key = RandomNumberGenerator.GetBytes(32);
    public string Protect(RetentionPlan plan)
    {
        var data = JsonSerializer.SerializeToUtf8Bytes(plan);
        return Convert.ToBase64String(data) + "." + Convert.ToBase64String(HMACSHA256.HashData(key, data));
    }
    public RetentionPlan Unprotect(string token, string actor, DateTimeOffset now)
    {
        if (token is null || token.Length > 16_000) throw new ArgumentException("Invalid retention approval.");
        try
        {
            var parts = token.Split('.'); if (parts.Length != 2) throw new ArgumentException("Invalid retention approval.");
            var data = Convert.FromBase64String(parts[0]); var signature = Convert.FromBase64String(parts[1]);
            if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, data), signature)) throw new ArgumentException("Invalid retention approval signature.");
            var plan = JsonSerializer.Deserialize<RetentionPlan>(data) ?? throw new ArgumentException("Invalid retention approval.");
            if (plan.Actor != actor || plan.ExpiresAt <= now || plan.ExpiresAt > now.AddMinutes(11) || plan.Cutoff > now.AddDays(-7) || plan.RetentionDays is < 7 or > 3650 || plan.BatchLimit is < 1 or > 50 || plan.MessageIds is null || plan.ExecutionIds is null || plan.MessageIds.Length + plan.ExecutionIds.Length > plan.BatchLimit || plan.MessageIds.Distinct().Count() != plan.MessageIds.Length || plan.ExecutionIds.Distinct().Count() != plan.ExecutionIds.Length) throw new ArgumentException("Expired or mismatched retention approval.");
            return plan;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or NullReferenceException) { throw new ArgumentException("Invalid retention approval."); }
    }
    public void Dispose() => CryptographicOperations.ZeroMemory(key);
}
