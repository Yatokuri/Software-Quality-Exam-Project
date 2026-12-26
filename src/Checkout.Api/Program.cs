using Checkout.Api.Clients;
using Checkout.Api.Interfaces;
using Checkout.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Application services
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CheckoutService>();

// Inventory HTTP client
builder.Services.AddHttpClient<IInventoryClient, InventoryClient>(
    client =>
    {
        client.BaseAddress = new Uri(builder.Configuration["ExternalApis:Inventory:BaseUrl"]!);

        client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("ExternalApis:Inventory:TimeoutSeconds"));
    });

// Payment HTTP client
builder.Services.AddHttpClient<IPaymentClient, PaymentClient>(
    client =>
    {
        client.BaseAddress = new Uri(builder.Configuration["ExternalApis:Payment:BaseUrl"]!);

        client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("ExternalApis:Payment:TimeoutSeconds"));
    });

// Allow the React development server to access the API
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("Frontend");

app.MapControllers();

app.Run();

public partial class Program { }