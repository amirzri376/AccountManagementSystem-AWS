using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Amazon.SimpleNotificationService;
using Amazon.S3;
using System.Net.Http.Headers;
using UserService.Lambda.Data;
using Amazon;

namespace UserService.Lambda;

/// <summary>
/// Dependency injection configuration for Lambda functions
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

            // EF Core
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new InvalidOperationException("DefaultConnection connection string is not configured");
            }
            
            services.AddDbContext<UserDbContext>(options =>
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

            // S3 with IAM role (no hardcoded credentials)
            services.AddSingleton<IAmazonS3>(_ =>
            {
                // Use IAM role for AWS credentials in Lambda
                return new AmazonS3Client();
            });

            // Okta HTTP client (real Okta Management API)
            // Okta:OrgUrl e.g. https://dev-12345.okta.com (no trailing slash)
            // Okta:ApiToken personal Okta API token (use Secrets in prod)
            services.AddHttpClient("Okta", client =>
            {
                var orgUrl = _configuration["Okta:OrgUrl"] ?? throw new InvalidOperationException("Okta:OrgUrl is not configured");
                var token = _configuration["Okta:ApiToken"] ?? throw new InvalidOperationException("Okta:ApiToken is not configured");

                client.BaseAddress = new Uri(orgUrl);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("SSWS", token);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            });

            // Register services for controllers
            services.AddTransient<Services.IUserService, Services.UserService>();
            services.AddTransient<Services.IS3Service, Services.S3Service>();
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
