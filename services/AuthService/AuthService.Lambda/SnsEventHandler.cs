using Amazon.Lambda.Core;
using Amazon.Lambda.SNSEvents;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using AuthService.Lambda.Services;
using AuthService.Lambda.Data;
using System.Text.Json;
using Amazon.SimpleNotificationService;


namespace AuthService.Lambda;

/// <summary>
/// SNS Event Handler for AuthService
/// </summary>
public class SnsEventHandler
{
    private readonly IServiceProvider _serviceProvider;

    public SnsEventHandler()
    {
        var host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                // Add the same services as Startup.cs
                services.AddControllers();
                
                // EF Core for AuthService database
                var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
                
                services.AddDbContext<AuthDbContext>(options =>
                    options.UseSqlServer(connectionString, sqlOptions => sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null)),
                    ServiceLifetime.Transient);
                
                // SNS with AWS SDK default credential chain
                services.AddSingleton<IAmazonSimpleNotificationService>(provider =>
                {
                    // Use AWS SDK default credential chain (IAM roles, environment variables, etc.)
                    var region = Amazon.RegionEndpoint.GetBySystemName(Environment.GetEnvironmentVariable("AWS_REGION"));

                    var config = new Amazon.SimpleNotificationService.AmazonSimpleNotificationServiceConfig
                    {
                        RegionEndpoint = region
                    };

                    // Let AWS SDK handle credentials automatically
                    return new Amazon.SimpleNotificationService.AmazonSimpleNotificationServiceClient(config);
                });

                // Register services
                services.AddTransient<IAuthService, Services.AuthService>();
            })
            .Build();

        _serviceProvider = host.Services;
    }

    /// <summary>
    /// Handle SNS events
    /// </summary>
    public async Task FunctionHandler(Stream inputStream, ILambdaContext context)
    {
        try
        {
            // Read the stream content
            using var reader = new StreamReader(inputStream);
            var jsonContent = await reader.ReadToEndAsync();
            
            context.Logger.LogInformation($"Raw SNS Event JSON: {jsonContent}");
            
            // Parse the JSON manually
            var snsEvent = System.Text.Json.JsonSerializer.Deserialize<SNSEvent>(jsonContent);
            
            if (snsEvent == null)
            {
                context.Logger.LogError("Failed to deserialize SNS event");
                return;
            }

            context.Logger.LogInformation($"SNS Event Records: {snsEvent.Records?.Count ?? -1}");
            
            if (snsEvent.Records == null || snsEvent.Records.Count == 0)
            {
                context.Logger.LogWarning("No SNS records found in event");
                return;
            }

            context.Logger.LogInformation($"Processing {snsEvent.Records.Count} SNS records");

            foreach (var record in snsEvent.Records)
            {
                try
                {
                    if (record?.Sns == null)
                    {
                        context.Logger.LogWarning("SNS record or Sns property is null, skipping");
                        continue;
                    }

                    context.Logger.LogInformation($"Processing SNS record: {record.Sns.MessageId}");
                    context.Logger.LogInformation($"Message: {record.Sns.Message}");

                    // Get the AuthService
                    using var scope = _serviceProvider.CreateScope();
                    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();

                    // Handle the user registration event
                    await authService.HandleUserRegisteredEventAsync(record.Sns.Message);

                    context.Logger.LogInformation($"Successfully processed SNS record: {record.Sns.MessageId}");
                }
                catch (Exception ex)
                {
                    context.Logger.LogError($"Error processing SNS record {record?.Sns?.MessageId ?? "unknown"}: {ex.Message}");
                    throw;
                }
            }
        }
        catch (Exception ex)
        {
            context.Logger.LogError($"Error in SNS event handler: {ex.Message}");
            throw;
        }
    }
}
