using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using M29.Operations.Support;

namespace M29.Operations.Solutions
{
    /// <summary>
    /// "Running" is what Windows knows about a service. "Working" is something else: can it reach
    /// the database, the broker, the ERP? A health check asks each dependency and sums up the
    /// answers, for a monitoring system to read.
    /// </summary>
    public static class HealthChecker
    {
        // EXERCISE 7a: Ask ONE dependency. This method never throws.
        //   - await check.Check() and build a HealthEntry from the check's name and the result.
        //   - It threw -> an entry with HealthStatus.Unhealthy and the exception's Message as description.
        public static async Task<HealthEntry> CheckOneAsync(HealthCheck check)
        {
            try
            {
                var result = await check.Check().ConfigureAwait(false);
                return new HealthEntry(check.Name, result.Status, result.Description);
            }
            catch (Exception error)
            {
                return new HealthEntry(check.Name, HealthStatus.Unhealthy, error.Message);
            }
        }

        // EXERCISE 7b: Ask ALL of them, at the same time, and sum up.
        //   - Start CheckOneAsync for every check and await them together (Task.WhenAll).
        //     The entries are in the order of the checks.
        //   - The overall status is the WORST one: Unhealthy beats Degraded beats Healthy.
        //     (The enum values are 0, 1, 2 in that order, so the worst is the maximum.)
        //   - No checks at all -> Healthy.
        public static async Task<HealthReport> CheckAsync(IEnumerable<HealthCheck> checks)
        {
            var entries = await Task.WhenAll(checks.Select(CheckOneAsync)).ConfigureAwait(false);

            var worst = HealthStatus.Healthy;
            foreach (var entry in entries)
            {
                if (entry.Status > worst) worst = entry.Status;
            }

            return new HealthReport(worst, entries);
        }

        // EXERCISE 7c: The HTTP status code a health endpoint answers with.
        // Unhealthy -> 503 (so that a load balancer or monitor reacts). Healthy and Degraded -> 200.
        public static int ToHttpStatus(HealthStatus status)
        {
            return status == HealthStatus.Unhealthy ? 503 : 200;
        }
    }
}
