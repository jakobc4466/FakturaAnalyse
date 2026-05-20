// Umut
namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Defines the contract for IUserRepository.
    /// </summary>
    public interface IUserRepository
    {
        Task<bool> ExistsAsync(string username, string password, CancellationToken ct);
        Task AddAsync(string username, string password, CancellationToken ct);
    }
}
