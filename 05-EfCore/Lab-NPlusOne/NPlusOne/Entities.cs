namespace DotnetBackendLab.NPlusOne;

// Lazy loading proxy'lerinin çalışması için navigation property'ler virtual olmalı.

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public virtual Customer Customer { get; set; } = null!;
    public decimal Total { get; set; }
    public DateTime CreatedAt { get; set; }
    public virtual ICollection<OrderLine> Lines { get; set; } = new List<OrderLine>();
}

public class OrderLine
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

/// <summary>Ekranda gösterilecek satır: sipariş no, müşteri adı, kalem sayısı, tutar.</summary>
public record OrderRow(int OrderId, string CustomerName, int LineCount, decimal Total);
