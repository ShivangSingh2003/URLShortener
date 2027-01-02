using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Channels;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;

namespace URLShortener.Infrastructure
{
    public class ChannelClickEventQueue : IClickEventQueue
    {
        private readonly Channel<Analytic> _channel;
        private readonly ILogger<ChannelClickEventQueue> _logger;
        private long _droppedCount;

        public ChannelClickEventQueue(ILogger<ChannelClickEventQueue> logger, int capacity = 10_000)
        {
            _logger = logger;
            var options = new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false
            };
            _channel = Channel.CreateBounded<Analytic>(options);
        }

        public bool TryEnqueue(Analytic clickEvent)
        {
            if (_channel.Writer.TryWrite(clickEvent))
                return true;

            long dropped = Interlocked.Increment(ref  _droppedCount);
            if (dropped % 1000 == 1)
                _logger.LogWarning("Click queue full. {DroppedCount} clicks dropped since startup", dropped);

            return false;
        }

        public ValueTask<Analytic> DequeueAsync(CancellationToken cancellationToken = default)
        {
            return _channel.Reader.ReadAsync(cancellationToken);
        }

        public async ValueTask<List<Analytic>> DequeueBatchAsync(int maxSize, CancellationToken cancellationToken = default)
        {
            var batch = new List<Analytic>(maxSize);
            await _channel.Reader.WaitToReadAsync(cancellationToken);

            while(batch.Count <  maxSize && _channel.Reader.TryRead(out var item))
            {
                batch.Add(item);
            }
            return batch;
        }
    }
}
