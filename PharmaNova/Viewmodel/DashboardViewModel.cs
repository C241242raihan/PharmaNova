namespace PharmaNova.ViewModels
{
    public class DashboardViewModel
    {
        public string Currency { get; set; } = "৳";
        public int LowStockLimit { get; set; }
        public int ExpiryAlertDays { get; set; }

        public bool IsCashierView { get; set; }
        public bool CanSell { get; set; }
        public bool CanViewMedicines { get; set; }
        public bool CanViewStockBatches { get; set; }
        public bool CanViewSalesHistory { get; set; }
        public bool CanViewSettings { get; set; }
        public bool CanViewCategories { get; set; }

        public int TotalMedicines { get; set; }
        public int ActiveMedicines { get; set; }

        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }

        public int ExpiringSoonCount { get; set; }
        public int ExpiredBatchCount { get; set; }

        public decimal TodaySalesAmount { get; set; }
        public int TodayInvoiceCount { get; set; }

        public decimal MyTodaySalesAmount { get; set; }
        public int MyTodayInvoiceCount { get; set; }

        public bool HasShopDetails { get; set; }
        public bool HasCategories { get; set; }
        public bool HasMedicines { get; set; }
        public bool HasStockBatches { get; set; }
        public bool HasSales { get; set; }

        public int CompletedStepsCount =>
            (HasShopDetails ? 1 : 0) +
            (HasCategories ? 1 : 0) +
            (HasMedicines ? 1 : 0) +
            (HasStockBatches ? 1 : 0) +
            (HasSales ? 1 : 0);

        public List<DailySalesPoint> Last7DaysSales { get; set; } = new();
        public List<LowStockAlertItem> LowStockItems { get; set; } = new();
        public List<ExpiryAlertItem> ExpiringItems { get; set; } = new();
        public List<RecentSaleItem> TodayRecentSales { get; set; } = new();
    }

    public class DailySalesPoint
    {
        public string DayLabel { get; set; } = string.Empty;
        public string DateLabel { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int InvoiceCount { get; set; }
    }

    public class LowStockAlertItem
    {
        public int MedicineId { get; set; }
        public string MedicineName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? UnitName { get; set; }
        public int CurrentStock { get; set; }
    }

    public class ExpiryAlertItem
    {
        public int BatchId { get; set; }
        public string MedicineName { get; set; } = string.Empty;
        public string BatchNumber { get; set; } = string.Empty;
        public DateOnly ExpiryDate { get; set; }
        public int Quantity { get; set; }
        public int DaysLeft { get; set; }
    }

    public class RecentSaleItem
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string TimeLabel { get; set; } = string.Empty;
        public string CustomerLabel { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal GrandTotal { get; set; }
    }
}