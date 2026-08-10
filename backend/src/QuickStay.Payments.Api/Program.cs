using Microsoft.EntityFrameworkCore;
using QuickStay.Payments.Api.Application.Interfaces;
using QuickStay.Payments.Api.Application.Services;
using QuickStay.Payments.Api.BuildingBlocks.Inbox;
using QuickStay.Payments.Api.BuildingBlocks.Messaging;
using QuickStay.Payments.Api.Domain.Interfaces;
using QuickStay.Payments.Api.Infrastructure.Messaging;
using QuickStay.Payments.Api.Infrastructure.Persistence;
using QuickStay.Payments.Api.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Its own database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<PaymentsDbContext>(options => options.UseNpgsql(connectionString));

// Same broker as everyone else
builder.Services.AddRabbitMqMessaging(builder.Configuration);

builder.Services.AddScoped<IInboxStore, InboxStore>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IPaymentService, PaymentService>();

// Saga participant: reacts to booking.reservation.cancelled.
builder.Services.AddHostedService<PaymentsSagaConsumerService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "QuickStay Payments API V1");
    c.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
