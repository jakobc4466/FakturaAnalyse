using System.Threading;
using System.Threading.Tasks;
using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace FakturaAutomation.Infrastructure.Persistence
{
    /// <summary>
    /// Represents UserRepository.
    /// </summary>
    public sealed class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public Task<bool> ExistsAsync(string username, string password, CancellationToken ct)
        {
            return _context.Users.AnyAsync(user => user.Username == username && user.Password == password, ct);
        }

        public async Task AddAsync(string username, string password, CancellationToken ct)
        {
            var user = new UserEntity
            {
                Username = username,
                Password = password,
                ConfirmPassword = password
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync(ct);
        }
    }
}
