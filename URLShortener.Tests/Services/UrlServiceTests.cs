using Microsoft.Extensions.Options;
using URLShortener.Application;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;
using URLShortener.Application.Services;
using URLShortener.Domain.Models;

namespace URLShortener.Tests.Services
{
    public class UrlServiceTests
    {
        [Fact]
        public async Task CreateAsync_WithValidUrl_CreatesUrlAndReturnsShortUrl()
        {
            var repository = new FakeUrlRepository();
            var service = CreateService(repository, new StubIdGenerator(62));

            var result = await service.CreateAsync(new CreateShortUrlRequest
            {
                LongUrl = "https://example.com/products?id=1"
            });

            Assert.Single(repository.AddedUrls);
            Assert.Equal(62, repository.AddedUrls[0].Id);
            Assert.Equal("10", repository.AddedUrls[0].ShortCode);
            Assert.Equal("https://example.com/products?id=1", result.LongUrl);
            Assert.Equal("https://sho.rt/10", result.ShortUrl);
        }

        [Fact]
        public async Task CreateAsync_WithNullRequest_ThrowsArgumentNullException()
        {
            var service = CreateService(new FakeUrlRepository(), new StubIdGenerator(1));

            await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(null!));
        }

        [Theory]
        [InlineData("")]
        [InlineData("example.com")]
        [InlineData("ftp://example.com")]
        public async Task CreateAsync_WithInvalidUrl_ThrowsInvalidUrlException(string longUrl)
        {
            var service = CreateService(new FakeUrlRepository(), new StubIdGenerator(1));

            await Assert.ThrowsAsync<InvalidUrlException>(() => service.CreateAsync(new CreateShortUrlRequest
            {
                LongUrl = longUrl
            }));
        }

        [Fact]
        public async Task GetUrlAnalyticsAsync_WhenUrlExists_AggregatesClicksAndMetadata()
        {
            var repository = new FakeUrlRepository
            {
                Url = new Url
                {
                    Id = 10,
                    LongUrl = "https://example.com",
                    ShortCode = "A",
                    CreatedAt = DateTime.UtcNow
                },
                Referrers =
                [
                    new ReferrerAnalytics { Referrer = "https://google.com", TotalClicksForReferrer = 3 },
                    new ReferrerAnalytics { Referrer = "Direct / unknown", TotalClicksForReferrer = 1 }
                ],
                Dates =
                [
                    new DateAnalytics { Date = new DateOnly(2026, 12, 20), TotalClicksForDate = 2 },
                    new DateAnalytics { Date = new DateOnly(2026, 12, 21), TotalClicksForDate = 2 }
                ]
            };
            var service = CreateService(repository, new StubIdGenerator(1));

            var result = await service.GetUrlAnalyticsAsync("A");

            Assert.NotNull(result);
            Assert.Equal("https://example.com", result.LongUrl);
            Assert.Equal("https://sho.rt/A", result.ShortUrl);
            Assert.Equal(4, result.TotalClicksForUrl);
            Assert.Equal(2, result.ReferrersInfo.Count);
            Assert.Equal(2, result.ClicksOverTime.Count);
        }

        [Fact]
        public async Task GetUrlAnalyticsAsync_WhenUrlDoesNotExist_ReturnsNull()
        {
            var service = CreateService(new FakeUrlRepository(), new StubIdGenerator(1));

            Assert.Null(await service.GetUrlAnalyticsAsync("missing"));
        }

        [Fact]
        public async Task ResolveAsync_WhenUrlExists_RecordsRedirectAnalyticsAndReturnsDestination()
        {
            var repository = new FakeUrlRepository
            {
                Url = new Url
                {
                    Id = 42,
                    LongUrl = "https://example.com/destination",
                    ShortCode = "abc",
                    CreatedAt = DateTime.UtcNow
                }
            };
            var service = CreateService(repository, new StubIdGenerator(1));

            var result = await service.ResolveAsync(new RedirectRequest
            {
                ShortCode = "abc",
                Referrer = "https://google.com",
                UserAgent = "TestAgent"
            });

            Assert.Equal("https://example.com/destination", result);
            Assert.Single(repository.AddedAnalytics);
            Assert.Equal(42, repository.AddedAnalytics[0].UrlId);
            Assert.Equal("https://google.com", repository.AddedAnalytics[0].Referrer);
            Assert.Equal("TestAgent", repository.AddedAnalytics[0].UserAgent);
        }

        [Fact]
        public async Task ResolveAsync_WhenUrlDoesNotExist_DoesNotRecordAnalytics()
        {
            var repository = new FakeUrlRepository();
            var service = CreateService(repository, new StubIdGenerator(1));

            var result = await service.ResolveAsync(new RedirectRequest { ShortCode = "missing" });

            Assert.Null(result);
            Assert.Empty(repository.AddedAnalytics);
        }

        private static UrlService CreateService(IUrlRepository repository, IIdGenerator idGenerator)
        {
            return new UrlService(
                idGenerator,
                repository,
                Options.Create(new ShortUrlOptions { BaseUrl = "https://sho.rt/" }));
        }

        private sealed class StubIdGenerator(long id) : IIdGenerator
        {
            public long GenerateNextId() => id;
        }

        private sealed class FakeUrlRepository : IUrlRepository
        {
            public Url? Url { get; set; }
            public List<Url> AddedUrls { get; } = [];
            public List<Analytic> AddedAnalytics { get; } = [];
            public List<ReferrerAnalytics> Referrers { get; set; } = [];
            public List<DateAnalytics> Dates { get; set; } = [];

            public Task AddShortUrlAsync(Url urlData, CancellationToken cancellationToken = default)
            {
                AddedUrls.Add(urlData);
                return Task.CompletedTask;
            }

            public Task<Url?> GetUrlByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(Url?.ShortCode == shortCode ? Url : null);
            }

            public Task<List<ReferrerAnalytics>> GetReferrerAnalyticsAsync(string shortCode, CancellationToken cancellationToken = default)
                => Task.FromResult(Referrers);

            public Task<List<DateAnalytics>> GetDateAnalyticsAsync(string shortCode, CancellationToken cancellationToken = default)
                => Task.FromResult(Dates);

            public Task AddAnalyticsAsync(Analytic analytics, CancellationToken cancellationToken = default)
            {
                AddedAnalytics.Add(analytics);
                return Task.CompletedTask;
            }
        }
    }
}
