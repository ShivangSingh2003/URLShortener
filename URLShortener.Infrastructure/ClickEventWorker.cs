using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using URLShortener.Application.Interfaces;

namespace URLShortener.Infrastructure
{
    public class ClickEventWorker(IClickEventQueue clickEventQueue, IServiceScopeFactory serviceScopeFactory, ILogger<ClickEventWorker> logger) : BackgroundService
    {
        private const int batchSize = 1000;
        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            int batches = 0;
            long rows = 0;
            double totalMs = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                var clickEventBatch = await clickEventQueue.DequeueBatchAsync(batchSize, cancellationToken);
                try
                {
                    long start = Stopwatch.GetTimestamp();

                    await using AsyncServiceScope scope = serviceScopeFactory.CreateAsyncScope();
                    var urlRepository = scope.ServiceProvider.GetRequiredService<IUrlRepository>();
                    await urlRepository.AddAnalyticsBatchAsync(clickEventBatch, cancellationToken);

                    totalMs += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    rows += clickEventBatch.Count;

                    if (++batches == 100)
                    {
                        logger.LogWarning(
                            "Last 100 batches: avg size {AvgSize:F0}, avg save {AvgMs:F1} ms, {RowsPerSecond:F0} rows/s",
                            rows / 100.0, totalMs / 100, rows / (totalMs / 1000));

                        batches = 0;
                        rows = 0;
                        totalMs = 0;
                    }
                }
                catch (Exception e) when (!(e is OperationCanceledException && cancellationToken.IsCancellationRequested))
                {
                    logger.LogError(e, "Failed to save a batch of {BatchSize} clicks", clickEventBatch.Count);
                }
            }
        }
    }
}
