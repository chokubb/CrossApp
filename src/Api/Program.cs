using Api.Endpoints;
using Api.Errors;
using Api.Validation;
using Core.Abstractions;
using CrossApp.Contracts;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

string webOrigin = builder.Configuration["Cors:WebOrigin"]
    ?? "http://localhost:5090";

builder.Services.AddCors(options => options.AddPolicy("WebClient", policy =>
    policy.WithOrigins(webOrigin)
        .AllowAnyHeader()
        .AllowAnyMethod()));

string rawConnectionString =
    builder.Configuration.GetConnectionString("AppDb")
    ?? "Data Source=../../data/app.db";

var connectionBuilder = new SqliteConnectionStringBuilder(rawConnectionString);
string databasePath = connectionBuilder.DataSource;

if (!Path.IsPathRooted(databasePath))
{
    databasePath = Path.Combine(
        builder.Environment.ContentRootPath, databasePath);
}

databasePath = Path.GetFullPath(databasePath);
Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
connectionBuilder.DataSource = databasePath;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionBuilder.ConnectionString));

builder.Services.AddScoped<IAsyncOrderStore, EfOrderStore>();
builder.Services.AddScoped<IValidator<SaveOrderRequest>, SaveOrderValidator>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors("WebClient");

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" }));
app.MapOrders();
app.Run();

public partial class Program { }
