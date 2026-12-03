using LinqToDB.Async;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace My.XXX.Persistence.Health;

public sealed class MenuSchemaHealthCheck(DBContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await db.Menus.AnyAsync(cancellationToken);
            await db.RoleMenu.AnyAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("菜单或角色菜单表不可用，请检查数据库迁移。", ex);
        }
    }
}
