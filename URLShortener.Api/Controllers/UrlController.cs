using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;

namespace URLShortener.Api.Controllers
{
    [ApiController]
    public class UrlController(IUrlService urlService) : ControllerBase
    {
        [HttpPost("api/urls")]
        public async Task<ActionResult<CreateShortUrlResponse>> CreateShortUrl(CreateShortUrlRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var response = await urlService.CreateAsync(request, cancellationToken);
                return Created(response.ShortUrl, response);
            }
            catch(InvalidUrlException e)
            {
                return BadRequest(e.Message);
            }
            
        }

        [HttpGet("{shortCode}")]
        public async Task<IActionResult> RedirectToLongUrl(string shortCode, CancellationToken cancellationToken)
        {
            var referrer = Request.Headers["Referer"].ToString();
            var userAgent = Request.Headers["User-Agent"].ToString();
            RedirectRequest redirectRequest = new RedirectRequest
            {
                ShortCode = shortCode,
                Referrer = string.IsNullOrWhiteSpace(referrer) ? null : referrer,
                UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent
            };
            var longUrl = await urlService.ResolveAsync(redirectRequest, cancellationToken);
            if(string.IsNullOrEmpty(longUrl))
            {
                return NotFound();
            }
            return Redirect(longUrl);
        }
        [Authorize]
        [HttpGet("api/{shortCode}/analytics")]
        public async Task<IActionResult> GetUrlAnalytics(string shortCode, CancellationToken cancellationToken)
        {
            var urlAnalytics = await urlService.GetUrlAnalyticsAsync(shortCode, cancellationToken);
            if (urlAnalytics == null)
            {
                return NotFound();
            }
            return Ok(urlAnalytics);
        }
    }
}
