using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Amazon.SimpleNotificationService;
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

            // SNS with AWS credentials
            services.AddSingleton<IAmazonSimpleNotificationService>(_ =>
            {
                var accessKeyId = _configuration["AWS:AccessKeyId"] ?? throw new InvalidOperationException("AWS:AccessKeyId is not configured");
                var secretAccessKey = _configuration["AWS:SecretAccessKey"] ?? throw new InvalidOperationException("AWS:SecretAccessKey is not configured");
                var region = Amazon.RegionEndpoint.GetBySystemName(_configuration["AWS:Region"] ?? "us-east-1");
                
                var config = new Amazon.SimpleNotificationService.AmazonSimpleNotificationServiceConfig 
                { 
                    RegionEndpoint = region 
                };
                
                return new Amazon.SimpleNotificationService.AmazonSimpleNotificationServiceClient(accessKeyId, secretAccessKey, config);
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
