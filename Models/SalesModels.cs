namespace SalesClient.Models;

public class LoginInput
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResult
{
    public string UserName { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public class CreateProductInput
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public class OrderItemDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<OrderItemDto> OrderItems { get; set; } = new();
}

public class CheckoutItemInput
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal? CostRate { get; set; }
}

public class CheckoutRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public bool AutoComplete { get; set; } = false;
    public decimal? CostRate { get; set; }
    public List<CheckoutItemInput> Items { get; set; } = new();
}

public class CompleteOrderRequest
{
    public decimal? CostRate { get; set; }
}

public class ProductReportDto
{
    public int Id { get; set; }
    public int? OrderReportId { get; set; }
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public int? StockQuantity { get; set; }
    public int TotalSold { get; set; }
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
    public decimal Profit { get; set; }
}

public class OrderReportDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string? CustomerName { get; set; }
    public string? OrderStatus { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalCost { get; set; }
    public decimal TotalProfit { get; set; }
    public List<ProductReportDto> ProductReports { get; set; } = new();
}

public class CompleteOrderResponse
{
    public OrderDto Order { get; set; } = new();
    public OrderReportDto OrderReport { get; set; } = new();
    public List<ProductReportDto> ProductReports { get; set; } = new();
}
