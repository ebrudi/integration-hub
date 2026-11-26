using IntegrationHub.Application.Operations;

namespace IntegrationHub.UnitTests;
public class RetentionApprovalTests
{
    static RetentionPlan Plan(DateTimeOffset now) => new(Guid.NewGuid(), "synthetic-admin", 30, 2, now.AddDays(-30), now.AddMinutes(10), [Guid.NewGuid()], [Guid.NewGuid()]);
    [Fact] public void SignedApprovalIsActorBoundAndRestartBound()
    {
        using var signer = new RetentionPlanSigner(); var now = DateTimeOffset.UtcNow; var plan = Plan(now); var token = signer.Protect(plan);
        Assert.Equal(plan.Id, signer.Unprotect(token, plan.Actor, now).Id);
        Assert.Throws<ArgumentException>(() => signer.Unprotect(token, "other-admin", now));
        using var restarted = new RetentionPlanSigner(); Assert.Throws<ArgumentException>(() => restarted.Unprotect(token, plan.Actor, now));
    }
    [Fact] public void TamperExpiryAndOversizedApprovalFailClosed()
    {
        using var signer = new RetentionPlanSigner(); var now = DateTimeOffset.UtcNow; var token = signer.Protect(Plan(now));
        Assert.Throws<ArgumentException>(() => signer.Unprotect("X" + token[1..], "synthetic-admin", now));
        Assert.Throws<ArgumentException>(() => signer.Unprotect(token, "synthetic-admin", now.AddMinutes(11)));
        Assert.Throws<ArgumentException>(() => signer.Unprotect(new string('x', 16001), "synthetic-admin", now));
        var excessive = Plan(now) with { BatchLimit = 51 }; Assert.Throws<ArgumentException>(() => signer.Unprotect(signer.Protect(excessive), "synthetic-admin", now));
    }
}
