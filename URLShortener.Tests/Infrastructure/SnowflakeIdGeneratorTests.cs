using URLShortener.Infrastructure;

namespace URLShortener.Tests.Infrastructure
{
    public class SnowflakeIdGeneratorTests
    {
        private readonly DateTimeOffset _epoch = new(2026, 12, 19, 0, 0, 0, TimeSpan.Zero);

        [Theory]
        [InlineData(-1)]
        [InlineData(16)]
        public void Constructor_WithInvalidWorkerId_Throws(int workerId)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SnowflakeIdGenerator(workerId, _epoch, new FixedTimeProvider(_epoch.AddMilliseconds(100))));
        }

        [Fact]
        public void GenerateNextId_EncodesTimestampWorkerAndSequence()
        {
            var generator = new SnowflakeIdGenerator(3, _epoch, new FixedTimeProvider(_epoch.AddMilliseconds(100)));

            var id = generator.GenerateNextId();

            Assert.Equal((100L << 12) | (3L << 8), id);
        }

        [Fact]
        public void GenerateNextId_WithinSameMillisecond_IncrementsSequence()
        {
            var generator = new SnowflakeIdGenerator(2, _epoch, new FixedTimeProvider(_epoch.AddMilliseconds(200)));

            var first = generator.GenerateNextId();
            var second = generator.GenerateNextId();

            Assert.Equal(first + 1, second);
        }

        [Fact]
        public void GenerateNextId_WhenClockIsBeforeEpoch_Throws()
        {
            var generator = new SnowflakeIdGenerator(1, _epoch, new FixedTimeProvider(_epoch.AddMilliseconds(-1)));

            Assert.Throws<InvalidOperationException>(() => generator.GenerateNextId());
        }

        [Fact]
        public void GenerateNextId_AfterTimestampCapacityIsExceeded_Throws()
        {
            var capacityMs = (1L << 41);
            var generator = new SnowflakeIdGenerator(1, _epoch, new FixedTimeProvider(_epoch.AddMilliseconds(capacityMs)));

            Assert.Throws<InvalidOperationException>(() => generator.GenerateNextId());
        }

        private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => utcNow;
        }
    }
}
