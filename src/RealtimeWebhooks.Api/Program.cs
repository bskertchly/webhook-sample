using Microsoft.EntityFrameworkCore;
using RealtimeWebhooks.Api.Middleware;
using RealtimeWebhooks.Application.Services;
using RealtimeWebhooks.Domain.Entities;
using RealtimeWebhooks.Infrastructure.BackgroundServices;
using RealtimeWebhooks.Infrastructure.Data;
using RealtimeWebhooks.Infrastructure.Webhooks;
using RealtimeWebhooks.Infrastructure.Webhooks.Adapters;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Get base URL for webhook adapters
var baseUrl = builder.Configuration["BaseUrl"] ?? "https://localhost:5001";

// Webhook entity adapter registry
var adapterRegistry = new WebhookEntityAdapterRegistry();
adapterRegistry.Register(new BookingWebhookAdapter(baseUrl));
adapterRegistry.Register(new CustomerWebhookAdapter(baseUrl));
builder.Services.AddSingleton<IWebhookEntityAdapterRegistry>(adapterRegistry);

// Webhook event queue
builder.Services.AddSingleton<IWebhookEventQueue>(new WebhookEventQueue(capacity: 1000));

// Webhook processor
builder.Services.AddScoped<IWebhookProcessor, WebhookProcessor>();

// Background services
builder.Services.AddHostedService<QueuedWebhookDispatcher>();
builder.Services.AddHostedService<WebhookRetryService>();

// EF Core interceptor
builder.Services.AddScoped<WebhookOutboxInterceptor>();

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=realtime-webhooks.db";

builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
{
    options.UseSqlite(connectionString)
           .AddInterceptors(serviceProvider.GetRequiredService<WebhookOutboxInterceptor>());
});

// Application services
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IBookingService, BookingService>();

// Add health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.MapControllers();
app.MapHealthChecks("/health");

// Ensure database is created and migrations are applied
using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.MigrateAsync();
        app.Logger.LogInformation("Database migration completed successfully.");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "An error occurred while migrating the database.");
        throw;
    }
}

app.Logger.LogInformation("Realtime Webhooks API starting...");

app.Run();

// Make the Program class public for testing purposes
public partial class Program { }
