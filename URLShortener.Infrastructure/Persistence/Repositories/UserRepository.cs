using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;
using URLShortener.Infrastructure.Persistence.Context;

namespace URLShortener.Infrastructure.Persistence.Repositories
{
    public class UserRepository(AppDbContext context) : IUserRepository
    {
        public async Task CreateUserAsync(User user, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(user);
            await context.Users.AddAsync(user, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> IsEmailRegisteredAsync(string emailId, CancellationToken cancellationToken = default)
        {
            bool isRegistered = await context.Users.AnyAsync(u => u.EmailId == emailId);
            return isRegistered;
        }

        public async Task<User?> GetUserByEmailAsync(string emailId, CancellationToken cancellationToken)
        {
            return await context.Users.FirstOrDefaultAsync(u => u.EmailId == emailId, cancellationToken);
            
        }
    }
}
