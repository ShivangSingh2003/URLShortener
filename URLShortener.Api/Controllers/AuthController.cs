using Microsoft.AspNetCore.Mvc;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;

namespace URLShortener.Api.Controllers
{
    [ApiController]
    public class AuthController(IAuthService authService) : Controller
    {
        [HttpPost("api/auth/register")]
        public async Task<IActionResult> Register(SignUpRequest signUpRequest, CancellationToken cancellationToken)
        {
            try
            {
                bool isRegistered = await authService.RegisterAsync(signUpRequest, cancellationToken);
                if (!isRegistered)
                {
                    return BadRequest("Registration details in invalid format.");
                }
                return StatusCode(StatusCodes.Status201Created);

            }
            catch(InvalidRegistrationDetailsException ex)
            {
                return Conflict(ex.Message);
            }  
        }

        [HttpPost("api/auth/login")]
        public async Task<IActionResult> Login(LoginRequest loginRequest, CancellationToken cancellationToken)
        {
            var loginResponse = await authService.LoginAsync(loginRequest, cancellationToken);
            if (loginResponse == null)
            {
                return Unauthorized("Invalid email or password.");
            }
            return Ok(loginResponse);
        }
    }
}
