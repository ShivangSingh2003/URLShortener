using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using URLShortener.Application.Interfaces;

namespace URLShortener.Infrastructure
{
    public class ClickEventWorker(IClickEventQueue clickEventQueue, IServiceScopeFactory serviceScopeFactory, IOptions<ClickEventWorkerOptions> options, ILogger<ClickEventWorker> logger) : BackgroundService
    {
        private readonly ClickEventWorkerOptions _options = options.Value;
        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation(
            "Starting {ConsumerCount} click consumers with batch size {BatchSize}",
            _options.ConsumerCount, _options.BatchSize);

            try
            {
                var consumers = Enumerable.Range(1, _options.ConsumerCount)
                    .Select(id => ConsumeAsync(id, cancellationToken));

                await Task.WhenAll(consumers);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && cancellationToken.IsCancellationRequested))
            {
                logger.LogError(ex, "Failed to execute background task");
            }
        }

        private async Task ConsumeAsync(int consumerId, CancellationToken cancellationToken)
        {
            int batches = 0;
            long rows = 0;
            double totalMs = 0;

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var clickEventBatch = await clickEventQueue.DequeueBatchAsync(_options.BatchSize, cancellationToken);
                    long start = Stopwatch.GetTimestamp();

                    await using AsyncServiceScope scope = serviceScopeFactory.CreateAsyncScope();
                    var urlRepository = scope.ServiceProvider.GetRequiredService<IUrlRepository>();
                    await urlRepository.AddAnalyticsBatchAsync(clickEventBatch, cancellationToken);

                    totalMs += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                    rows += clickEventBatch.Count;

                    if (++batches == 100)
                    {
                        logger.LogWarning(
                            "Consumer Id : {ConsumerId}, Last 100 batches: avg size {AvgSize:F0}, avg save {AvgMs:F1} ms, {RowsPerSecond:F0} rows/s",
                            consumerId, rows / 100.0, totalMs / 100, rows / (totalMs / 1000));

                        batches = 0;
                        rows = 0;
                        totalMs = 0;
                    }
                }
                catch (Exception e) when (!(e is OperationCanceledException && cancellationToken.IsCancellationRequested))
                {
                    logger.LogError(e, "Consumer Id : {ConsumerId}, Failed to process a batch", consumerId);
                }
            }
        }
    }
}
