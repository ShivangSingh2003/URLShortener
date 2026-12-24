using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.DTOs;

namespace URLShortener.Application.Interfaces
{
    public interface IAuthService
    {
        Task<bool> RegisterAsync(SignUpRequest signUpRequest, CancellationToken cancellationToken);
        Task<LoginResponse?> LoginAsync(LoginRequest loginRequest, CancellationToken cancellationToken);
    }
}
