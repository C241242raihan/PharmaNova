using PharmaNova.Models;
using PharmaNova.ViewModels;

namespace PharmaNova.Services
{
    public interface ISslCommerzService
    {
        bool IsLiveSandboxConfigured();
        Task<SslCommerzInitResult> InitiatePaymentAsync(
            Sale sale,
            string shopName,
            string baseUrl,
            CancellationToken cancellationToken = default);
    }
}