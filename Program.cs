using Microsoft.OpenApi.Models;
using SalesClient.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var authUrl = builder.Configuration["ServiceUrls:AuthService"] ?? "http://localhost:5144";
var productUrl = builder.Configuration["ServiceUrls:ProductService"] ?? "http://localhost:5145";
var orderUrl = builder.Configuration["ServiceUrls:OrderService"] ?? "http://localhost:5146";
var reportUrl = builder.Configuration["ServiceUrls:ReportService"] ?? "http://localhost:5147";

builder.Services.AddHttpClient("AuthService", c => c.BaseAddress = new Uri(authUrl));
builder.Services.AddHttpClient("ProductService", c => c.BaseAddress = new Uri(productUrl));
builder.Services.AddHttpClient("OrderService", c => c.BaseAddress = new Uri(orderUrl));
builder.Services.AddHttpClient("ReportService", c => c.BaseAddress = new Uri(reportUrl));

builder.Services.AddScoped<SoaGatewayClient>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Sales Workflow Client API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT lấy từ Bài thực hành số 2"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.Run();
