using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Interfaces
{
    public interface IClickEventQueue
    {
        bool TryEnqueue(Analytic clickEvent);
        ValueTask<Analytic> DequeueAsync(CancellationToken cancellationToken = default);
        public ValueTask<List<Analytic>> DequeueBatchAsync(int maxSize, CancellationToken cancellationToken = default);
    }
}
