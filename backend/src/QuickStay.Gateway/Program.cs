var builder = WebApplication.CreateBuilder(args);

// Config-driven proxy: routes and clusters (destinations) come entirely
// from appsettings/env vars, see the "ReverseProxy" section below.
// Nothing service-specific is hardcoded in this file - adding a third
// backend service later is an appsettings change, not a code change.
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            // Local dev fallback only - always set Cors:AllowedOrigins explicitly outside Development.
            policy.SetIsOriginAllowed(_ => true).AllowAnyHeader().AllowAnyMethod();
        }
        else
        {
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
        }
    });
});

var app = builder.Build();

app.UseCors("Frontend");

// Every request gets a correlation id here, at the one place all traffic
// passes through, and it's forwarded downstream. Once a request fans out
// across bookingApi/paymentsApi/RabbitMQ consumers, this header is what
// lets you grep logs across services for a single user action.
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers.TryGetValue("X-Correlation-Id", out var existing)
        && !string.IsNullOrWhiteSpace(existing)
        ? existing.ToString()
        : Guid.NewGuid().ToString("N");

    context.Request.Headers["X-Correlation-Id"] = correlationId;

    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Correlation-Id"] = correlationId;
        return Task.CompletedTask;
    });

    await next();
});

// Answered directly by the gateway - never proxied, so it stays up even
// if a downstream service is unreachable. Useful for compose/orchestrator
// health checks pointed at the gateway itself.
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.MapReverseProxy();

app.Run();
