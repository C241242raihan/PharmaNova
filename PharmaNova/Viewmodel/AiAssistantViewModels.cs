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
}