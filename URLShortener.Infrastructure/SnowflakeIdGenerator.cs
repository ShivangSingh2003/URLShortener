using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.Interfaces;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace URLShortener.Infrastructure
{
    public class SnowflakeIdGenerator : IIdGenerator
    {
        //Bits Layout of Id -> 1 unused bit, 41 Timestamp bits, 4 WorkerId bits, 8 Sequence Bits
        private const int WorkerIdBits = 4;
        private const int SequenceBits = 8;
        private const int TimestampBits = 41;

        private const long MaxWorkerId = (1L << WorkerIdBits) - 1;     // 15
        private const long MaxSequence = (1L << SequenceBits) - 1;     // 255
        private const long MaxTimestamp = (1L << TimestampBits) - 1;   // ~69.7 years of milliseconds

        private const int WorkerIdShift = SequenceBits;
        private const int TimestampShift = WorkerIdBits + SequenceBits;

        // Small backwards clock jumps are waited out; anything bigger is refused.
        private const long MaxClockDriftMs = 5;

        private TimeProvider _timeProvider;
        private long _lastTimestamp = -1;
        private readonly long _workerId;
        private long _sequence;
        private readonly long _epochTimeMs;
        private readonly object _lock = new();


        public SnowflakeIdGenerator(int workerId, DateTimeOffset epochTimestamp, TimeProvider? timeProvider = null)
        {
            if(workerId < 0 || workerId > MaxWorkerId)
            {
                throw new ArgumentOutOfRangeException();
            }
            _workerId = workerId;
            _epochTimeMs = epochTimestamp.ToUnixTimeMilliseconds();
            _timeProvider = timeProvider ?? TimeProvider.System;
        }
        public long GenerateNextId()
        {
            lock (_lock)
            {
                long currentTimestamp = CurrentTimestamp();
                if (currentTimestamp < _lastTimestamp)
                {
                    long drift = _lastTimestamp - currentTimestamp;
                    if(drift > MaxClockDriftMs)
                    {
                        throw new InvalidOperationException($"System clock moved backwards by {drift} ms; refusing to generate IDs.");
                    }
                    currentTimestamp = WaitUntil(_lastTimestamp);
                }
                if(currentTimestamp == _lastTimestamp)
                {
                    _sequence = (_sequence + 1) & MaxSequence;
                    if(_sequence == 0)
                    {
                        //since all 256 sequence numbers have been used up, we need to wait for the next millisecond to generate a new ID
                        currentTimestamp = WaitUntil(_lastTimestamp + 1);
                    }

                }
                else
                {
                    _sequence = 0;
                }

                _lastTimestamp = currentTimestamp;
                return (currentTimestamp << TimestampShift) | (_workerId << WorkerIdShift) | _sequence;
            }
        }

        private long CurrentTimestamp()
        {
            long elapsedTime = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds() - _epochTimeMs;
            if (elapsedTime < 0)
            {
                throw new InvalidOperationException("Current time is before the configured epoch.");
            }
            if(elapsedTime > MaxTimestamp)
            {
                throw new InvalidOperationException("Timestamp overflow. Timestamp no longer fits in 41 bits; the epoch is exhausted.");
            }
            return elapsedTime;
        }

        private long WaitUntil(long targetTimestamp)
        {
            long currentTimestamp = CurrentTimestamp();
            while (currentTimestamp <= targetTimestamp)
            {
                Thread.Yield();
                currentTimestamp = CurrentTimestamp();
            }
            return currentTimestamp;
        }
    }
}
