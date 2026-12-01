using System.Text.Json;
using PharmaNova.Models;
using PharmaNova.ViewModels;

namespace PharmaNova.Services
{
    public class SslCommerzService : ISslCommerzService
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<SslCommerzService> _logger;

        public SslCommerzService(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<SslCommerzService> logger)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public bool IsLiveSandboxConfigured()
        {
            var storeId = _configuration["SslCommerz:StoreId"];
            var storePass = _configuration["SslCommerz:StorePassword"];
            return !string.IsNullOrWhiteSpace(storeId) && !string.IsNullOrWhiteSpace(storePass);
        }

        public async Task<SslCommerzInitResult> InitiatePaymentAsync(
            Sale sale,
            string shopName,
            string baseUrl,
            CancellationToken cancellationToken = default)
        {
            var tranId = $"PN-{sale.InvoiceNumber}-{DateTime.UtcNow:HHmmss}";
            var storeId = _configuration["SslCommerz:StoreId"];
            var storePass = _configuration["SslCommerz:StorePassword"];

            // If real SSLCommerz Sandbox credentials are configured in User Secrets, call the official Sandbox API
            if (!string.IsNullOrWhiteSpace(storeId) && !string.IsNullOrWhiteSpace(storePass))
            {
                try
                {
                    var isLive = string.Equals(_configuration["SslCommerz:IsLive"], "true", StringComparison.OrdinalIgnoreCase);
                    var endpoint = isLive
                        ? "https://securepay.sslcommerz.com/gwprocess/v4/api.php"
                        : "https://sandbox.sslcommerz.com/gwprocess/v4/api.php";

                    var formFields = new Dictionary<string, string>
                    {
                        ["store_id"] = storeId.Trim(),
                        ["store_passwd"] = storePass.Trim(),
                        ["total_amount"] = sale.GrandTotal.ToString("0.00"),
                        ["currency"] = "BDT",
                        ["tran_id"] = tranId,
                        ["success_url"] = $"{baseUrl}/OnlinePayment/Success?saleId={sale.Id}&tranId={Uri.EscapeDataString(tranId)}",
                        ["fail_url"] = $"{baseUrl}/OnlinePayment/Fail?saleId={sale.Id}&tranId={Uri.EscapeDataString(tranId)}",
                        ["cancel_url"] = $"{baseUrl}/OnlinePayment/Cancel?saleId={sale.Id}&tranId={Uri.EscapeDataString(tranId)}",
                        ["cus_name"] = string.IsNullOrWhiteSpace(sale.CustomerName) ? "Walk-in Customer" : sale.CustomerName,
                        ["cus_email"] = "customer@pharmanova.local",
                        ["cus_add1"] = "Chattogram",
                        ["cus_city"] = "Chattogram",
                        ["cus_country"] = "Bangladesh",
                        ["cus_phone"] = string.IsNullOrWhiteSpace(sale.CustomerPhone) ? "01700000000" : sale.CustomerPhone,
                        ["shipping_method"] = "NO",
                        ["product_name"] = $"Pharmacy Invoice {sale.InvoiceNumber}",
                        ["product_category"] = "Healthcare",
                        ["product_profile"] = "general"
                    };

                    var client = _httpClientFactory.CreateClient();
                    client.Timeout = TimeSpan.FromSeconds(20);

                    using var content = new FormUrlEncodedContent(formFields);
                    using var response = await client.PostAsync(endpoint, content, cancellationToken);
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);

                    using var doc = JsonDocument.Parse(body);
                    var status = doc.RootElement.TryGetProperty("status", out var st) ? st.GetString() : null;
                    var gatewayUrl = doc.RootElement.TryGetProperty("GatewayPageURL", out var gw) ? gw.GetString() : null;

                    if (string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(gatewayUrl))
                    {
                        return new SslCommerzInitResult
                        {
                            Success = true,
                            GatewayPageUrl = gatewayUrl,
                            TransactionId = tranId,
                            IsSimulatedSandbox = false
                        };
                    }

                    var failReason = doc.RootElement.TryGetProperty("failedreason", out var fr) ? fr.GetString() : "SSLCommerz initialization failed.";
                    _logger.LogWarning("SSLCommerz Sandbox returned non-success: {Reason}", failReason);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not reach external SSLCommerz endpoint; falling back to built-in Sandbox simulator.");
                }
            }

            // Built-in interactive SSLCommerz Sandbox Checkout page (always works offline or without credentials)
            return new SslCommerzInitResult
            {
                Success = true,
                GatewayPageUrl = $"/OnlinePayment/SandboxCheckout?saleId={sale.Id}&tranId={Uri.EscapeDataString(tranId)}",
                TransactionId = tranId,
                IsSimulatedSandbox = true
            };
        }
    }
}