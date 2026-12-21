using Microsoft.EntityFrameworkCore;
using URLShortener.Domain.Models;
using URLShortener.Infrastructure.Persistence.Context;
using URLShortener.Infrastructure.Persistence.Repositories;

namespace URLShortener.Tests.Infrastructure
{
    public class UrlRepositoryTests
    {
        [Fact]
        public async Task AddAndGetShortUrl_RoundTripsThroughContext()
        {
            var databaseName = Guid.NewGuid().ToString();
            await using var context = CreateContext(databaseName);
            var repository = new UrlRepository(context);
            var url = new Url
            {
                Id = 42,
                LongUrl = "https://example.com",
                ShortCode = "abc",
                CreatedAt = new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc)
            };

            await repository.AddShortUrlAsync(url);

            await using var readContext = CreateContext(databaseName);
            var readRepository = new UrlRepository(readContext);
            var saved = await readRepository.GetUrlByShortCodeAsync("abc");
            Assert.NotNull(saved);
            Assert.Equal(42, saved.Id);
            Assert.Equal("https://example.com", saved.LongUrl);
        }

        [Fact]
        public async Task AnalyticsQueries_GroupByReferrerAndDate()
        {
            await using var context = CreateContext();
            var url = new Url
            {
                Id = 100,
                LongUrl = "https://example.com",
                ShortCode = "A",
                CreatedAt = DateTime.UtcNow
            };
            context.Urls.Add(url);
            context.Analytics.AddRange(
                new Analytic { UrlId = 100, Url = url, Referrer = "google", UserAgent = "A", ClickedAt = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc) },
                new Analytic { UrlId = 100, Url = url, Referrer = "google", UserAgent = "B", ClickedAt = new DateTime(2026, 12, 20, 11, 0, 0, DateTimeKind.Utc) },
                new Analytic { UrlId = 100, Url = url, Referrer = null, UserAgent = null, ClickedAt = new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc) });
            await context.SaveChangesAsync();
            var repository = new UrlRepository(context);

            var referrers = await repository.GetReferrerAnalyticsAsync("A");
            var dates = await repository.GetDateAnalyticsAsync("A");

            Assert.Equal(2, referrers.Count);
            Assert.Equal("google", referrers[0].Referrer);
            Assert.Equal(2, referrers[0].TotalClicksForReferrer);
            Assert.Equal("Direct / unknown", referrers[1].Referrer);
            Assert.Equal(2, dates.Count);
            Assert.Equal(new DateOnly(2026, 12, 20), dates[0].Date);
            Assert.Equal(2, dates[0].TotalClicksForDate);
        }

        [Fact]
        public async Task AddAnalyticsAsync_AddsAndPersistsRecord()
        {
            await using var context = CreateContext();
            var url = new Url
            {
                Id = 200,
                LongUrl = "https://example.com",
                ShortCode = "B",
                CreatedAt = DateTime.UtcNow
            };
            context.Urls.Add(url);
            await context.SaveChangesAsync();
            var repository = new UrlRepository(context);

            await repository.AddAnalyticsAsync(new Analytic
            {
                UrlId = 200,
                Url = url,
                Referrer = "direct",
                UserAgent = "Agent",
                ClickedAt = DateTime.UtcNow
            });

            Assert.Single(context.Analytics);
        }

        [Fact]
        public async Task AppDbContext_ModelDefinesUniqueShortCodeAndCascadeAnalytics()
        {
            await using var context = CreateContext();

            var urlEntity = context.Model.FindEntityType(typeof(Url));
            Assert.NotNull(urlEntity);
            Assert.NotNull(urlEntity.GetIndexes().Single(index =>
                index.Properties.Count == 1 && index.Properties[0].Name == nameof(Url.ShortCode)).IsUnique);

            var analyticEntity = context.Model.FindEntityType(typeof(Analytic));
            Assert.NotNull(analyticEntity);
            var urlForeignKey = analyticEntity.GetForeignKeys()
                .Single(foreignKey => foreignKey.Properties.Count == 1 && foreignKey.Properties[0].Name == nameof(Analytic.UrlId));
            Assert.Equal(DeleteBehavior.Cascade, urlForeignKey.DeleteBehavior);
        }

        private static AppDbContext CreateContext(string? databaseName = null)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
                .Options;
            var context = new AppDbContext(options)
            {
                Urls = null!,
                Users = null!,
                Analytics = null!
            };
            context.Urls = context.Set<Url>();
            context.Users = context.Set<User>();
            context.Analytics = context.Set<Analytic>();
            return context;
        }
    }
}
