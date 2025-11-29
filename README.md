# Realtime Webhooks Sample

A clean architecture .NET 8 application demonstrating near real-time webhook processing using the outbox pattern.

## Architecture

This project follows clean architecture principles with clear separation of concerns:

```
src/
├── RealtimeWebhooks.Api/          # Web API layer
├── RealtimeWebhooks.Application/   # Application services
├── RealtimeWebhooks.Domain/        # Domain models
├── RealtimeWebhooks.Infrastructure/ # Data access & external services
└── RealtimeWebhooks.Shared/        # Shared DTOs and contracts
```

## Key Features

### Security Features
- Input validation for email format and date ranges
- Global exception handler that prevents information disclosure in production
- Comprehensive error handling throughout the application
- Secure error responses that don't leak internal details

### Reliability Features
- **Queue resilience**: Queue overflow returns false instead of throwing, with immediate 1-minute retry scheduling
- **True exponential backoff**: Uses `NextAttemptAfter` field for proper time-based delays (1min, 2min, 4min, 8min, 16min)
- **No retry hammering**: Failed endpoints aren't retried until backoff period expires
- **Terminal failure handling**: Events exceeding max retries are marked permanently failed with `FailedAt` timestamp
- **Observable failures**: Queue capacity issues and retry attempts are logged and tracked
- **Transaction consistency**: Database commits never fail due to infrastructure constraints

### Performance Features
- Bounded channels to prevent memory exhaustion under load
- `AsNoTracking()` queries for improved read performance
- Database indexes for common query patterns
- Efficient `ExecuteUpdateAsync` for webhook status updates

### Implementation Quality
- Thread-safe interceptor using `ConcurrentBag`
- Proper cancellation token support throughout
- Memory leak prevention in background services
- Retry count tracking for failed webhooks

### Architecture
- Clean architecture with distinct layers
- Repository pattern for data access
- Proper dependency injection throughout
- Comprehensive logging and monitoring

## Running the Application

```bash
# Build the solution
dotnet build

# Run the API
cd src/RealtimeWebhooks.Api
dotnet run
```

The API will be available at `http://localhost:5000` with Swagger UI in development mode.

## API Endpoints

- `GET /api/health` - Health check endpoint
- `GET /api/bookings` - Get all bookings
- `GET /api/bookings/{id}` - Get specific booking
- `POST /api/bookings` - Create new booking (triggers webhook)

## Testing the Webhook Flow

```bash
# Create a booking
curl -X POST http://localhost:5000/api/bookings \
  -H "Content-Type: application/json" \
  -d '{
    "customerEmail": "test@example.com",
    "start": "2024-01-01T10:00:00Z",
    "end": "2024-01-01T11:00:00Z"
  }'
```

Watch the console logs to see the webhook events being processed in the background.

## Database

Uses SQLite with EF Core migrations. The database schema is created automatically at runtime when the application starts.

**Schema Management**: 
- Database and tables are created automatically on first run via EF Core migrations
- Clean initial migration includes all required fields and optimized indexes
- No pre-shipped database file - schema is generated from `InitialCreate` migration
- Includes retry tracking fields (`LastAttemptAt`, `NextAttemptAfter`, `FailedAt`) and performance indexes

**Migration**: The app will automatically apply the `InitialCreate` migration on startup, or run `dotnet ef database update` manually.

## Next Steps

- Implement actual HTTP webhook delivery (replace simulation in `ProcessWebhookEvent`)
- Add webhook endpoint configuration and signing
- Implement authentication/authorization for API endpoints  
- Add comprehensive unit tests
- Add monitoring and metrics for webhook delivery success rates
- Implement webhook payload signing for security