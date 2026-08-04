using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LetterGenerator.Infrastructure.Data;
using LetterGenerator.Core.Interfaces;
using LetterGenerator.Infrastructure.Services;
using LetterGenerator.Api.Services;
using LetterGenerator.Core.Entities;
using System;
using System.Linq;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("A valid DefaultConnection string is required in configuration.");
}

builder.Services.AddDbContext<LetterGeneratorDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IPdfGeneratorService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<PdfGeneratorService>>();
    var chromeExecutablePath = builder.Configuration["Puppeteer:ChromeExecutablePath"];
    return new PdfGeneratorService(
        logger,
        string.IsNullOrWhiteSpace(chromeExecutablePath) ? null : chromeExecutablePath);
});

builder.Services.AddScoped<CoordinatePdfGeneratorService>();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? new[] { "http://localhost:5173", "https://localhost:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddMemoryCache();

if (builder.Environment.IsDevelopment())
{
  builder.Services.AddSingleton<LetterGenerator.Api.Services.IFileScanService, LetterGenerator.Api.Services.NoOpFileScanService>();
}
else
{
  builder.Services.AddSingleton<LetterGenerator.Api.Services.IFileScanService, LetterGenerator.Api.Services.FileScanService>();
}
builder.Services.AddScoped<ICsvTemplateValidationService, CsvTemplateValidationService>();

builder.Services.AddSingleton<IBatchJobQueue, InMemoryBatchJobQueue>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddSingleton<IEmailService, NoOpEmailService>();
builder.Services.AddHostedService<BatchProcessingService>();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var exceptionHandler = context.Features.Get<IExceptionHandlerFeature>();
        var exception = exceptionHandler?.Error;
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

        if (exception is not null)
        {
            logger.LogError(exception, "Unhandled exception caught by global handler.");
        }

        var problemDetails = new ProblemDetails
        {
            Title = "An unexpected error occurred",
            Status = StatusCodes.Status500InternalServerError,
            Detail = app.Environment.IsDevelopment()
                ? exception?.Message
                : "A server error occurred while processing your request."
        };

        await context.Response.WriteAsJsonAsync(problemDetails);
    });
  });

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("DefaultCorsPolicy");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthorization();
app.Use(async (context, next) =>
{
  context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data: https:; style-src 'self' 'unsafe-inline' https:; font-src 'self' https:; connect-src 'self';";
  await next();
});

app.Use(async (context, next) =>
{
  var cache = context.RequestServices.GetRequiredService<IMemoryCache>();
  var ip = context.Connection.RemoteIpAddress?.ToString() ?? "anon";
  var key = $"rl:{ip}";
  var current = cache.Get<int?>(key) ?? 0;
  const int LIMIT = 300; // requests per minute per IP
  if (current >= LIMIT)
  {
    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
    await context.Response.WriteAsync("Too many requests");
    return;
  }

  cache.Set(key, current + 1, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1) });
  await next();
});
app.MapControllers();
app.MapFallbackToFile("index.html");

using var scope = app.Services.CreateScope();
var services = scope.ServiceProvider;
try
{
    var context = services.GetRequiredService<LetterGeneratorDbContext>();
    await context.Database.EnsureCreatedAsync();
}
catch (Exception ex)
{
    var logger = services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "An error occurred creating the database.");
}

app.Run();
