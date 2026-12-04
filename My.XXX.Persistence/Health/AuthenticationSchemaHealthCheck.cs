using My.XXX.Application.Authentication.Ports;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System;
using System.Threading;
using System.Threading.Tasks;
namespace My.XXX.Persistence.Health;

public sealed class AuthenticationSchemaHealthCheck(IAuthenticationStore sessions) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await sessions.GetActiveSessionAsync("health-schema-probe", DateTime.UtcNow, cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("请检查身份认证数据库迁移。", ex);
        }
    }
}
