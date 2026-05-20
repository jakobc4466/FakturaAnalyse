using FakturaAutomation.Application.Contracts;


// Umut
namespace FakturaAutomation.Application.Features.Users
{
    /// <summary>
    /// Represents UserAccountService.
    /// </summary>
    public sealed class UserAccountService
    {
        private readonly IUserRepository _repository;

        public UserAccountService(IUserRepository repository)
        {
            _repository = repository;
        }

        public Task<bool> AuthenticateAsync(string username, string password, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return Task.FromResult(false);
            }

            return _repository.ExistsAsync(username, password, ct);
        }

        public Task RegisterAsync(string username, string password, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException("Username cannot be empty.", nameof(username));
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("Password cannot be empty.", nameof(password));
            }

            return _repository.AddAsync(username, password, ct);
        }
    }
}
