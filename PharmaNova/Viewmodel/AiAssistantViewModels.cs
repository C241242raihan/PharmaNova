namespace PharmaNova.ViewModels
{
    public class AiAssistantPageViewModel
    {
        public string ShopName { get; set; } = "PharmaNova Pharmacy";
        public string Currency { get; set; } = "৳";
        public bool IsApiKeyConfigured { get; set; }
        public int ActiveMedicines { get; set; }
        public int LowStockCount { get; set; }
        public int ExpiringSoonCount { get; set; }
        public decimal TodaySalesAmount { get; set; }
        public int TodayInvoiceCount { get; set; }
    }

    public class AiChatTurn
    {
        public string Role { get; set; } = "user";
        public string Text { get; set; } = string.Empty;
    }

    public class AiChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public List<AiChatTurn> History { get; set; } = new();
    }

    public class AiChatResponse
    {
        public bool Success { get; set; }
        public string Reply { get; set; } = string.Empty;
        public string? Error { get; set; }
        public string Timestamp { get; set; } = DateTime.Now.ToString("hh:mm tt");
    }

    public class MedicineAutoFillRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Strength { get; set; }
    }

    public class MedicineAutoFillResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public string? Strength { get; set; }
        public string? GenericName { get; set; }
        public string? ManufacturerName { get; set; }
        public string? CategoryName { get; set; }
        public string? MedicineTypeName { get; set; }
        public string? UnitName { get; set; }
        public int UnitsPerStrip { get; set; } = 1;
        public int StripsPerBox { get; set; } = 1;
    }
}