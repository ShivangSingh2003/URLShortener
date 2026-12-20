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
        public async Task<IActionResult> RedirectToLongUrl(
        string shortCode, CancellationToken cancellationToken)
        {
            var longUrl = await urlService.ResolveAsync(shortCode, cancellationToken);
            if(string.IsNullOrEmpty(longUrl))
            {
                return NotFound();
            }
            return Redirect(longUrl);
        }
    }
}
