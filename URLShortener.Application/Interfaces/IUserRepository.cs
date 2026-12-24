using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Interfaces
{
    public interface IUserRepository
    {
        Task<bool> IsEmailRegisteredAsync(string emailId, CancellationToken cancellationToken);
        Task CreateUserAsync(User user, CancellationToken cancellationToken);
        Task<User?> GetUserByEmailAsync(string emailId, CancellationToken cancellationToken);
    }
}
