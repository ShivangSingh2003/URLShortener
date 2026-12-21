using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using URLShortener.Api.Controllers;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;

namespace URLShortener.Tests.Controllers
{
    public class UrlControllerTests
    {
        [Fact]
        public async Task CreateShortUrl_WhenCreated_ReturnsCreatedAtShortUrl()
        {
            var service = new StubUrlService
            {
                CreateResponse = new CreateShortUrlResponse
                {
                    LongUrl = "https://example.com",
                    ShortUrl = "https://sho.rt/A",
                    CreatedAt = DateTime.UtcNow
                }
            };
            var controller = CreateController(service);

            var result = await controller.CreateShortUrl(new CreateShortUrlRequest
            {
                LongUrl = "https://example.com"
            }, CancellationToken.None);

            var created = Assert.IsType<CreatedResult>(result.Result);
            Assert.Equal("https://sho.rt/A", created.Location);
            Assert.Same(service.CreateResponse, created.Value);
        }

        [Fact]
        public async Task CreateShortUrl_WhenUrlIsInvalid_ReturnsBadRequest()
        {
            var service = new StubUrlService
            {
                CreateException = new InvalidUrlException("Invalid URL format.")
            };
            var controller = CreateController(service);

            var result = await controller.CreateShortUrl(new CreateShortUrlRequest
            {
                LongUrl = "not-a-url"
            }, CancellationToken.None);

            var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal("Invalid URL format.", badRequest.Value);
        }

        [Fact]
        public async Task RedirectToLongUrl_WhenFound_RedirectsAndPassesRequestMetadata()
        {
            var service = new StubUrlService { ResolveResult = "https://example.com" };
            var controller = CreateController(service);
            controller.Request.Headers.Referer = "https://google.com";
            controller.Request.Headers.UserAgent = "TestAgent";

            var result = await controller.RedirectToLongUrl("A", CancellationToken.None);

            var redirect = Assert.IsType<RedirectResult>(result);
            Assert.Equal("https://example.com", redirect.Url);
            Assert.Equal("A", service.RedirectRequest?.ShortCode);
            Assert.Equal("https://google.com", service.RedirectRequest?.Referrer);
            Assert.Equal("TestAgent", service.RedirectRequest?.UserAgent);
        }

        [Fact]
        public async Task RedirectToLongUrl_WhenNotFound_ReturnsNotFound()
        {
            var controller = CreateController(new StubUrlService());

            var result = await controller.RedirectToLongUrl("missing", CancellationToken.None);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetUrlAnalytics_WhenFound_ReturnsOk()
        {
            var response = new UrlAnalyticsResponse
            {
                LongUrl = "https://example.com",
                ShortUrl = "https://sho.rt/A",
                TotalClicksForUrl = 2
            };
            var controller = CreateController(new StubUrlService { AnalyticsResponse = response });

            var result = await controller.GetUrlAnalytics("A", CancellationToken.None);

            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Same(response, ok.Value);
        }

        [Fact]
        public async Task GetUrlAnalytics_WhenMissing_ReturnsNotFound()
        {
            var controller = CreateController(new StubUrlService());

            var result = await controller.GetUrlAnalytics("missing", CancellationToken.None);

            Assert.IsType<NotFoundResult>(result);
        }

        private static UrlController CreateController(IUrlService service)
        {
            var controller = new UrlController(service);
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            return controller;
        }

        private sealed class StubUrlService : IUrlService
        {
            public CreateShortUrlResponse? CreateResponse { get; set; }
            public string? ResolveResult { get; set; }
            public UrlAnalyticsResponse? AnalyticsResponse { get; set; }
            public InvalidUrlException? CreateException { get; set; }
            public RedirectRequest? RedirectRequest { get; private set; }

            public async Task<CreateShortUrlResponse> CreateAsync(CreateShortUrlRequest request, CancellationToken cancellationToken = default)
            {
                if (CreateException != null)
                {
                    throw CreateException;
                }

                return await Task.FromResult(CreateResponse!);
            }

            public Task<string?> ResolveAsync(RedirectRequest request, CancellationToken cancellationToken = default)
            {
                RedirectRequest = request;
                return Task.FromResult(ResolveResult);
            }

            public Task<UrlAnalyticsResponse?> GetUrlAnalyticsAsync(string shortCode, CancellationToken cancellationToken = default)
                => Task.FromResult(AnalyticsResponse);
        }
    }
}
