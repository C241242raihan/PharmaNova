using Microsoft.AspNetCore.Mvc.Rendering;

namespace PharmaNova.ViewModels
{
    public class BarcodeStudioViewModel
    {
        public string ShopName { get; set; } = "PharmaNova Pharmacy";
        public string Currency { get; set; } = "৳";
        public int? SelectedMedicineId { get; set; }
        public int? SelectedBatchId { get; set; }
        public int Quantity { get; set; } = 12;
        public bool ShowPrice { get; set; } = true;
        public bool ShowExpiry { get; set; } = true;
        public bool ShowBatch { get; set; } = true;
        public List<SelectListItem> Medicines { get; set; } = new();
        public List<BarcodeBatchOption> Batches { get; set; } = new();
        public BarcodeLabelData? PreviewLabel { get; set; }
    }

    public class BarcodeBatchOption
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public string BatchNumber { get; set; } = string.Empty;
        public string ExpiryText { get; set; } = string.Empty;
        public int AvailableQuantity { get; set; }
    }

    public class BarcodeLabelData
    {
        public int MedicineId { get; set; }
        public string ShopName { get; set; } = string.Empty;
        public string MedicineLabel { get; set; } = string.Empty;
        public string? GenericName { get; set; }
        public string BarcodeValue { get; set; } = string.Empty;
        public string? BatchNumber { get; set; }
        public string? ExpiryDateText { get; set; }
        public string PriceText { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public bool ShowPrice { get; set; }
        public bool ShowExpiry { get; set; }
        public bool ShowBatch { get; set; }
    }

    public class SslCommerzInitResult
    {
        public bool Success { get; set; }
        public string? GatewayPageUrl { get; set; }
        public string? TransactionId { get; set; }
        public string? Error { get; set; }
        public bool IsSimulatedSandbox { get; set; }
    }

    public class SandboxCheckoutViewModel
    {
        public int SaleId { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string ShopName { get; set; } = string.Empty;
        public string Currency { get; set; } = "৳";
        public decimal Amount { get; set; }
        public string TransactionId { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
    }
}