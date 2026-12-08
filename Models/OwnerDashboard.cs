public class OwnerDashboard
{
    public string Period { get; set; } = "month";
    public decimal RestockingSpend { get; set; }
    public decimal PaymentsMade { get; set; }
    public decimal TotalDebt { get; set; }
    public decimal SpoilageLoss { get; set; }

    public List<string> SupplierNames { get; set; } = new List<string>();
    public List<decimal> SupplierBalances { get; set; } = new List<decimal>();
    public List<DeliveryRow> RecentDeliveries { get; set; } = new List<DeliveryRow>();
}

public class DeliveryRow
{
    public string InvoiceNo { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public DateTime DeliveryDate { get; set; }
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public string Status { get; set; } = string.Empty;
}