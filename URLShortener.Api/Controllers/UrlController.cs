using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using System.Numerics;
using System.Security.Claims;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;

namespace URLShortener.Api.Controllers
{
    [ApiController]
    public class UrlController(IUrlService urlService) : ControllerBase
    {
        [HttpPost("api/urls")]
        public async Task<ActionResult<CreateShortUrlResponse>> CreateShortUrl(CreateShortUrlRequest request, CancellationToken cancellationToken)
        {
            if(!StringValues.IsNullOrEmpty(Request.Headers.Authorization) && User.Identity?.IsAuthenticated != true) //invalid token
            {
                return Unauthorized("Invalid or expired token.");
            }
            try
            {
                int? userId = null;
                if (User.Identity?.IsAuthenticated == true)
                {
                    var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
                    if (int.TryParse(claim, out int id))
                    {
                        userId = id;
                    }
                    else
                    {
                        return Unauthorized("Invalid or expired token.");
                    }
                }
                var response = await urlService.CreateAsync(request, userId, cancellationToken);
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
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!int.TryParse(claim, out int userId))
            {
                return Unauthorized("Invalid or expired token.");
            }
            else
            {
                var urlAnalytics = await urlService.GetUrlAnalyticsAsync(shortCode, userId, cancellationToken);
                if (urlAnalytics == null)
                {
                    return NotFound();
                }
                return Ok(urlAnalytics);
            }  
        }

        [Authorize]
        [HttpGet("api/users/me/urls")]
        public async Task<IActionResult> GetUserOwnedUrls(CancellationToken cancellationToken)
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!int.TryParse(claim, out int userId) || userId <= 0)
            {
                return Unauthorized("Invalid or expired token.");
            }
            var userOwnedUrls = await urlService.GetUserUrlsAsync(userId, cancellationToken);
            return Ok(userOwnedUrls); 
        }

    }
}
