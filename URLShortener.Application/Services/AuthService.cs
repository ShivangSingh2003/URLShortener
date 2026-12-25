using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Services
{
    public class AuthService(IUserRepository userRepository, IPasswordHasher passwordHasher, ITokenGenerator tokenGenerator) : IAuthService
    {
        public async Task<bool> RegisterAsync(SignUpRequest signUpRequest, CancellationToken cancellationToken)
        {
            string normalizedEmailId = NormalizeEmail(signUpRequest.EmailId);
            bool isExistingUser = await userRepository.IsEmailRegisteredAsync(normalizedEmailId, cancellationToken);
            if(isExistingUser)
            {
                throw new InvalidRegistrationDetailsException("User with this email is already registered."); // User already exists
            }
            string hashedPassword = passwordHasher.HashUserPassword(signUpRequest.Password);
            User user = new User
            {
                EmailId = normalizedEmailId,
                PasswordHash = hashedPassword,
                CreatedAt = DateTime.UtcNow
            };
            await userRepository.CreateUserAsync(user, cancellationToken);
            return true;
        }

        public async Task<LoginResponse?> LoginAsync(LoginRequest loginRequest, CancellationToken cancellationToken)
        {
            string normalizedEmailId = NormalizeEmail(loginRequest.EmailId);
            var user = await userRepository.GetUserByEmailAsync(normalizedEmailId, cancellationToken);
            if(user == null)
            {
                return null;
            }
            bool isPasswordMatched = passwordHasher.VerifyUserPassword(user.PasswordHash, loginRequest.Password);
            if (!isPasswordMatched)
            {
                return null;
            }
            string token = tokenGenerator.GenerateToken(user, out DateTime? expiry);
            var loginResponse = new LoginResponse
            {
                Token = token,
                TokenExpiry = expiry
            };
            return loginResponse;
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    }
}
