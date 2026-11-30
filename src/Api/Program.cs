using Api.Contracts;
using Api.Endpoints;
using Api.Errors;
using Api.Validation;
using Core;
using Core.Abstractions;
using Core.Storage;
using FluentValidation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// OpenAPI та стандартні HTTP-помилки.
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Сховище для API: один екземпляр на час
// роботи сервера, із початковими 18 замовленнями.
builder.Services.AddSingleton<InMemoryOrderStore>(
    _ => new InMemoryOrderStore(SampleData.Orders()));

builder.Services.AddSingleton<IAsyncOrderStore>(
    provider =>
        provider.GetRequiredService<InMemoryOrderStore>());

// Валідація вхідних DTO.
builder.Services.AddScoped<
    IValidator<SaveOrderRequest>,
    SaveOrderValidator>();

var app = builder.Build();

// Обробка винятків без показу внутрішнього stack trace.
app.UseExceptionHandler();

// Документація доступна тільки в Development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Перевірка доступності сервера.
app.MapGet(
    "/health",
    () => TypedResults.Ok(new { status = "ok" }));

// Реєструємо наші маршрути замовлень.
app.MapOrders();

app.Run();

// Потрібно для інтеграційних тестів.
public partial class Program
{
}