using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Amazon.SimpleNotificationService;
using AuthService.Lambda.Services;
using AuthService.Lambda.Data;
using Amazon;

namespace AuthService.Lambda;

/// <summary>
/// Dependency injection configuration for AuthService Lambda functions
/// </summary>
public class Startup
{
    private readonly IConfiguration _configuration;

    public Startup(IConfiguration configuration) => _configuration = configuration;

    public void ConfigureServices(IServiceCollection services)
    {
        try
        {
            // Add MVC controllers
            services.AddControllers();

            // EF Core for AuthService database
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException("DefaultConnection connection string is not configured");
            }
            
            services.AddDbContext<AuthDbContext>(options =>
                options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorNumbersToAdd: null)),
                ServiceLifetime.Transient);

            // SNS with IAM role (no hardcoded credentials)
            services.AddSingleton<IAmazonSimpleNotificationService>(_ =>
            {
                // Use IAM role for AWS credentials in Lambda
                return new Amazon.SimpleNotificationService.AmazonSimpleNotificationServiceClient();
            });

            // Register services for controllers
            services.AddTransient<IAuthService, Services.AuthService>();
        }
        catch (Exception ex)
        {
            // Log configuration errors
            Console.WriteLine($"Error during service configuration: {ex}");
            throw;
        }
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseRouting();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}