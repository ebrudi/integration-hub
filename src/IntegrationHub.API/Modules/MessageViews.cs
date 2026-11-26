using System.Security.Claims;
using IntegrationHub.Application.Workflows;
using IntegrationHub.Domain;
using System.Linq.Expressions;

namespace IntegrationHub.API.Modules;

public static class MessageViews
{
    public static readonly Expression<Func<Message, MessageSummary>> Summary = m => new(m.Id, m.CorrelationId, m.Source, m.Target, m.SourceFormat, m.TargetFormat, m.Status, m.CreatedAt, m.DurationMs, m.Attempts, m.Error, m.MappingId, m.SendToErp, m.AsyncProcessing, m.DispatchGeneration, m.NextAttemptAt, m.Origin, m.WorkflowExecutionId);
    public static object For(Message message, ClaimsPrincipal user, bool includePayload = true)
    {
        var access = includePayload && (user.IsInRole("Admin") || user.IsInRole("Integration Developer") || user.IsInRole("Operator"));
        var payload = access ? WorkflowPayloadMask.Mask(message.Payload) : null;
        var output = access ? WorkflowPayloadMask.Mask(message.Output) : null;
        return new
        {
            message.Id, message.CorrelationId, message.Source, message.Target, message.SourceFormat, message.TargetFormat,
            message.Status, message.CreatedAt, message.DurationMs, message.Attempts, message.Error, message.IdempotencyKey,
            message.Origin, message.WorkflowExecutionId, message.MappingId, message.SendToErp, message.AsyncProcessing, message.DispatchGeneration, message.NextAttemptAt,
            Payload = payload, Output = output, PayloadAccess = access,
            PayloadMasked = access && (payload != message.Payload || output != message.Output),
            History = message.History.OrderBy(x => x.At).ThenBy(x => x.Id).ToArray()
        };
    }
}

public sealed record MessageSummary(Guid Id, string CorrelationId, string Source, string Target, string SourceFormat, string TargetFormat, string Status, DateTimeOffset CreatedAt, long DurationMs, int Attempts, string? Error, Guid? MappingId, bool SendToErp, bool AsyncProcessing, int DispatchGeneration, DateTimeOffset? NextAttemptAt, string Origin, Guid? WorkflowExecutionId)
{
    public string? Payload => null;
    public string? Output => null;
    public bool PayloadAccess => false;
    public bool PayloadMasked => false;
    public IReadOnlyList<MessageEvent> History => [];
}

public sealed class DailyActivity
{
    public DateOnly Day { get; set; }
    public long Total { get; set; }
    public long Successful { get; set; }
    public long Failed { get; set; }
}
