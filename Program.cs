using Serilog;
using Server;
using Server.Interfaces;
using Server.Interfaces;
using Server.Services;
using Server.Utilities;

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

// builder.Services.AddScoped<OracleService>();

builder.Services.AddScoped<IDynamicQueryExecutor, DynamicQueryExecutor>();

builder.Services.AddScoped<IAccessManagementService, AccessManagementService>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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
            // You can add more specific cases based on mySqlEx.Number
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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
