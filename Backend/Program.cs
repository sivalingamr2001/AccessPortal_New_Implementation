using Serilog;
using Server;
using Server.Interfaces;
using Server.Services;
using Server.Utilities;
using Scalar.AspNetCore; // 1. Add the Scalar namespace

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) =>
{
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", context.HostingEnvironment.ApplicationName)
        .Enrich.WithProperty("Environment", context.HostingEnvironment.EnvironmentName);
});

builder.Services.AddDynamicDapper(builder.Configuration);

builder.Services.AddScoped<IDynamicQueryExecutor, DynamicQueryExecutor>();
builder.Services.AddScoped<IAccessManagementService, AccessManagementService>();

builder.Services.AddControllers();

// 2. Keep or add OpenApi support (Scalar reads the OpenAPI spec JSON)
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
        var exception = exceptionHandlerPathFeature?.Error;

        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(exception, "Unhandled exception: {Message}", exception?.Message);

        var status = StatusCodes.Status500InternalServerError;
        var message = "An unexpected error occurred. Please try again later.";

        if (exception is MySqlConnector.MySqlException mySqlEx)
        {
            status = StatusCodes.Status400BadRequest;
            message = "A database error occurred. Please check your input.";
        }
        else if (exception is InvalidOperationException)
        {
            status = StatusCodes.Status404NotFound;
            message = exception.Message;
        }

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { Message = message });
    });
});

// 3. Configure Scalar instead of Swagger UI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // Exposes the openapi.json endpoint
    app.MapScalarApiReference(); // Accessible at /scalar/v1 by default
}

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
