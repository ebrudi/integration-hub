using System.Diagnostics;
using System.Text;
using System.Text.Json;
using IntegrationHub.Application;
using IntegrationHub.Domain;
using Microsoft.EntityFrameworkCore;

namespace IntegrationHub.Infrastructure;
public sealed class MessageProcessor(HubDbContext db, TransformationEngine engine, HttpClient http, string erpUrl)
{
    public async Task Process(Message m, CancellationToken ct = default, string? correctedPayload = null, DispatchEnvelope? dispatch = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM \"Messages\" WHERE \"Id\"={m.Id} FOR UPDATE", ct);
        await db.Entry(m).ReloadAsync(ct);
        if (m.Origin == "Workflow") return; // Observation only: never deliver a workflow a second time.
        if (dispatch != null && (!m.AsyncProcessing || m.DispatchGeneration != dispatch.Generation || m.Attempts + 1 != dispatch.Attempt))
            return;
        if (m.Status == "Successful" || m.Status == "Processing" || m.Attempts >= 3)
            return;
        if (correctedPayload != null)
            m.Payload = correctedPayload;
        var timer = Stopwatch.StartNew();
        m.Attempts++;
        m.Status = "Processing";
        m.History.Add(new() { Status = "Processing", Detail = $"Attempt {m.Attempts}" });
        try
        {
            List<MappingRule>? rules = null;
            if (m.MappingId.HasValue)
            {
                var mapping = await db.Mappings.FindAsync([m.MappingId.Value], ct) ?? throw new ArgumentException("Mapping not found.");
                rules = JsonSerializer.Deserialize<List<MappingRule>>(mapping.RulesJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }

            m.Output = engine.Transform(m.Payload, m.SourceFormat, m.TargetFormat, rules);
            if (m.SendToErp)
            {
                if (m.TargetFormat.ToUpperInvariant() != "JSON")
                    throw new ArgumentException("ERP demo requires JSON output.");
                using var request = new HttpRequestMessage(HttpMethod.Post, erpUrl)
                {
                    Content = new StringContent(m.Output, Encoding.UTF8, "application/json")
                };
                request.Headers.Add("Idempotency-Key", m.Id.ToString());
                using var response = await http.SendAsync(request, ct);
                response.EnsureSuccessStatusCode();
            }

            m.Status = "Successful";
            m.Error = null;
            m.NextAttemptAt = null;
            m.History.Add(new() { Status = "Successful", Detail = m.SendToErp ? "Transformed and delivered to local ERP mock." : "Transformation completed." });
        }
        catch (Exception ex)when (!ct.IsCancellationRequested)
        {
            m.Status = "Failed";
            m.Error = ex is HttpRequestException or TaskCanceledException ? "Local ERP delivery failed." : ex is ArgumentException or System.Xml.XmlException or JsonException or FormatException ? ex.Message : "Processing failed.";
            m.NextAttemptAt = (ex is HttpRequestException or TaskCanceledException) && m.Attempts < 3 ? DateTimeOffset.UtcNow.AddSeconds(Math.Pow(2, m.Attempts) * 5) : null;
            m.History.Add(new() { Status = "Failed", Detail = m.Error });
            if (dispatch != null)
            {
                m.NextAttemptAt = m.Attempts < MessagingDispatch.MaximumAttempts ? DateTimeOffset.UtcNow.AddSeconds(Math.Pow(2, m.Attempts) * 5) : null;
                if (m.Attempts >= MessagingDispatch.MaximumAttempts)
                {
                    m.Status = "DeadLettered";
                    m.History.Add(new() { Status = "DeadLettered", Detail = "Maximum three processing attempts reached; operator reprocessing required." });
                }
                MessagingDispatch.Enqueue(db, m, m.Status == "DeadLettered" ? "dead" : $"retry.{m.Attempts}");
            }
        }
        finally
        {
            m.DurationMs = timer.ElapsedMilliseconds;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
    }
}
