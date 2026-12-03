using InvestmentPerformance.Api.Data;
using InvestmentPerformance.Api.Domain;
using InvestmentPerformance.Api.Dtos;
using InvestmentPerformance.Api.Middleware;
using InvestmentPerformance.Api.Pricing;
using InvestmentPerformance.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Keep log lines readable: no trace/span ids (the per-request RequestId scope is enough).
builder.Logging.Configure(options => options.ActivityTrackingOptions = ActivityTrackingOptions.None);

// An in-memory SQLite database lives only as long as its connection, so one connection is kept open for
// the whole application lifetime. Data is seeded at startup and resets on restart.
var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
builder.Services.AddSingleton(connection);
builder.Services.AddDbContext<InvestmentDbContext>((sp, options) =>
    options.UseSqlite(sp.GetRequiredService<SqliteConnection>()));

builder.Services.AddScoped<IInvestmentRepository, InvestmentRepository>();
builder.Services.AddScoped<IInvestmentService, InvestmentService>();
builder.Services.AddSingleton<IPriceProvider, StubPriceProvider>();
builder.Services.AddSingleton<InvestmentPerformanceCalculator>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddControllers();
// Invalid ids (not a number, zero, negative) get the same error body as every other failure.
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = context => new ObjectResult(new ApiError(
        StatusCodes.Status400BadRequest,
        "Bad Request",
        "User and investment ids must be positive whole numbers.",
        context.HttpContext.Request.Path,
        DateTimeOffset.UtcNow))
    {
        StatusCode = StatusCodes.Status400BadRequest
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InvestmentDbContext>();
    db.Database.EnsureCreated();
    SeedData.Seed(db);
}

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Bodiless error responses (unknown path, wrong HTTP method) also get the standard error body.
app.UseStatusCodePages(context => ExceptionHandlingMiddleware.WriteAsync(
    context.HttpContext,
    context.HttpContext.Response.StatusCode,
    context.HttpContext.Response.StatusCode switch
    {
        StatusCodes.Status404NotFound => "No resource exists at this path.",
        StatusCodes.Status405MethodNotAllowed => "This endpoint only supports GET.",
        _ => "The request could not be processed."
    }));

app.MapControllers();

app.Run();

/// <summary>Makes the entry point visible to the integration tests.</summary>
public partial class Program;
