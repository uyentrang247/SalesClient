using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SalesClient.Models;
using SalesClient.Services;

namespace SalesClient.Controllers;

[ApiController]
[Route("api")]
public class SalesController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly SoaGatewayClient _gateway;

    public SalesController(SoaGatewayClient gateway)
    {
        _gateway = gateway;
    }

    private string GetAuthHeader() => Request.Headers.Authorization.ToString();

    private ContentResult RawJson(int statusCode, string body)
    {
        return new ContentResult
        {
            StatusCode = statusCode,
            Content = string.IsNullOrWhiteSpace(body) ? "{}" : body,
            ContentType = "application/json"
        };
    }

    [HttpPost("auth/login")]
    public async Task<IActionResult> Login([FromBody] LoginInput request)
    {
        var (status, body) = await _gateway.SendRawAsync("AuthService", HttpMethod.Post, "/login", request);
        return RawJson(status, body);
    }

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts()
    {
        var (status, body) = await _gateway.SendRawAsync("ProductService", HttpMethod.Get, "/products", null, GetAuthHeader());
        return RawJson(status, body);
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductInput request)
    {
        var (status, body) = await _gateway.SendRawAsync("ProductService", HttpMethod.Post, "/products", request, GetAuthHeader());
        return RawJson(status, body);
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders()
    {
        var (status, body) = await _gateway.SendRawAsync("OrderService", HttpMethod.Get, "/orders", null, GetAuthHeader());
        return RawJson(status, body);
    }

    [HttpGet("orders/{id:int}")]
    public async Task<IActionResult> GetOrder(int id)
    {
        var (status, body) = await _gateway.SendRawAsync("OrderService", HttpMethod.Get, $"/orders/{id}", null, GetAuthHeader());
        return RawJson(status, body);
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
    {
        var token = GetAuthHeader();
        if (string.IsNullOrWhiteSpace(token))
            return Unauthorized(new { message = "Vui lòng đăng nhập để lấy token JWT" });

        if (request.Items == null || request.Items.Count == 0)
            return BadRequest(new { message = "Giỏ hàng đang trống" });

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
                return BadRequest(new { message = "Số lượng đặt mua phải lớn hơn 0" });

            var (pStatus, pBody) = await _gateway.SendRawAsync("ProductService", HttpMethod.Get, $"/products/{item.ProductId}", null, token);
            if (pStatus != 200)
                return RawJson(pStatus, pBody);

            var product = JsonSerializer.Deserialize<ProductDto>(pBody, JsonOptions);
            if (product == null || product.Quantity < item.Quantity)
                return BadRequest(new { message = $"Sản phẩm '{product?.Name ?? item.ProductId.ToString()}' không đủ tồn kho" });
        }

        var (orderStatus, orderBody) = await _gateway.SendRawAsync(
            "OrderService",
            HttpMethod.Post,
            "/orders",
            new
            {
                customerName = request.CustomerName,
                customerEmail = request.CustomerEmail,
                status = "pending"
            },
            token);

        if (orderStatus < 200 || orderStatus >= 300)
            return RawJson(orderStatus, orderBody);

        var createdOrder = JsonSerializer.Deserialize<OrderDto>(orderBody, JsonOptions);
        if (createdOrder == null)
            return StatusCode(500, new { message = "Không đọc được dữ liệu đơn hàng vừa tạo" });

        foreach (var item in request.Items)
        {
            var (itemStatus, itemBody) = await _gateway.SendRawAsync(
                "OrderService",
                HttpMethod.Post,
                "/order_items",
                new
                {
                    orderId = createdOrder.Id,
                    productId = item.ProductId,
                    quantity = item.Quantity
                },
                token);

            if (itemStatus < 200 || itemStatus >= 300)
                return RawJson(itemStatus, itemBody);
        }

        if (request.AutoComplete)
        {
            return await CompleteOrderInternalAsync(createdOrder.Id, request.CostRate, token);
        }

        var (finalStatus, finalBody) = await _gateway.SendRawAsync("OrderService", HttpMethod.Get, $"/orders/{createdOrder.Id}", null, token);
        return RawJson(finalStatus, finalBody);
    }

    [HttpPut("orders/{id:int}/complete")]
    public async Task<IActionResult> CompleteOrder(int id, [FromBody] CompleteOrderRequest? request)
    {
        var token = GetAuthHeader();
        if (string.IsNullOrWhiteSpace(token))
            return Unauthorized(new { message = "Vui lòng đăng nhập để lấy token JWT" });

        return await CompleteOrderInternalAsync(id, request?.CostRate, token);
    }

    private async Task<IActionResult> CompleteOrderInternalAsync(int orderId, decimal? costRate, string token)
    {
        var (updateStatus, updateBody) = await _gateway.SendRawAsync(
            "OrderService",
            HttpMethod.Put,
            $"/orders/{orderId}",
            new { status = "completed" },
            token);

        if (updateStatus < 200 || updateStatus >= 300)
            return RawJson(updateStatus, updateBody);

        var updatedOrder = JsonSerializer.Deserialize<OrderDto>(updateBody, JsonOptions);
        if (updatedOrder == null)
            return StatusCode(500, new { message = "Không đọc được dữ liệu đơn hàng sau khi cập nhật" });

        var rate = costRate ?? 0.7m;

        var (orderReportStatus, orderReportBody) = await _gateway.SendRawAsync(
            "ReportService",
            HttpMethod.Post,
            "/reports/orders",
            new
            {
                orderId = updatedOrder.Id,
                costRate = rate
            },
            token);

        if (orderReportStatus < 200 || orderReportStatus >= 300)
            return RawJson(orderReportStatus, orderReportBody);

        var orderReport = JsonSerializer.Deserialize<OrderReportDto>(orderReportBody, JsonOptions);
        if (orderReport == null)
            return StatusCode(500, new { message = "Không đọc được dữ liệu báo cáo đơn hàng" });

        var productReports = new List<ProductReportDto>();
        var distinctProductIds = updatedOrder.OrderItems
            .Select(i => i.ProductId)
            .Distinct()
            .ToList();

        foreach (var productId in distinctProductIds)
        {
            var (prStatus, prBody) = await _gateway.SendRawAsync(
                "ReportService",
                HttpMethod.Post,
                "/reports/products",
                new
                {
                    orderReportId = orderReport.Id,
                    productId = productId,
                    costRate = rate
                },
                token);

            if (prStatus >= 200 && prStatus < 300)
            {
                var pr = JsonSerializer.Deserialize<ProductReportDto>(prBody, JsonOptions);
                if (pr != null)
                    productReports.Add(pr);
            }
        }

        return Ok(new CompleteOrderResponse
        {
            Order = updatedOrder,
            OrderReport = orderReport,
            ProductReports = productReports
        });
    }

    [HttpGet("reports/orders")]
    public async Task<IActionResult> GetOrderReports()
    {
        var (status, body) = await _gateway.SendRawAsync("ReportService", HttpMethod.Get, "/reports/orders", null, GetAuthHeader());
        return RawJson(status, body);
    }

    [HttpGet("reports/orders/{id:int}")]
    public async Task<IActionResult> GetOrderReport(int id)
    {
        var (status, body) = await _gateway.SendRawAsync("ReportService", HttpMethod.Get, $"/reports/orders/{id}", null, GetAuthHeader());
        return RawJson(status, body);
    }

    [HttpGet("reports/products")]
    public async Task<IActionResult> GetProductReports()
    {
        var (status, body) = await _gateway.SendRawAsync("ReportService", HttpMethod.Get, "/reports/products", null, GetAuthHeader());
        return RawJson(status, body);
    }

    [HttpGet("reports/products/{id:int}")]
    public async Task<IActionResult> GetProductReport(int id)
    {
        var (status, body) = await _gateway.SendRawAsync("ReportService", HttpMethod.Get, $"/reports/products/{id}", null, GetAuthHeader());
        return RawJson(status, body);
    }
}
