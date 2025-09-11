using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.Lambda.SNSEvents;
using Amazon.SimpleNotificationService;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using UserService.Lambda.Services;
using UserService.Lambda.Data;
using Amazon.Lambda.Serialization.SystemTextJson;

namespace UserService.Lambda;

/// <summary>
/// SNS Event Handler for UserService to process user events from other services
/// </summary>
public class SnsEventHandler
{
    private readonly IServiceProvider _serviceProvider;

    public SnsEventHandler()
    {
        // Create a minimal service provider for SNS event handling
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Add logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Debug);
        });

        // Add configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: true)
            .AddEnvironmentVariables()
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        // Add database context
        services.AddDbContext<UserDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            options.UseSqlServer(connectionString);
        });

        // Add SNS client
        services.AddSingleton<IAmazonSimpleNotificationService>(provider =>
        {
            // Use AWS SDK default credential chain (IAM roles, environment variables, etc.)
            var region = Amazon.RegionEndpoint.GetBySystemName(Environment.GetEnvironmentVariable("AWS_REGION"));

            var config = new AmazonSimpleNotificationServiceConfig
            {
                RegionEndpoint = region
            };

            // Let AWS SDK handle credentials automatically
            return new AmazonSimpleNotificationServiceClient(config);
        });

        // Register services
        services.AddTransient<IUserService, Services.UserService>();
    }

    /// <summary>
    /// Lambda function handler for SNS events
    /// </summary>
    /// <param name="snsEvent">SNS event containing user events</param>
    /// <param name="context">Lambda context</param>
    /// <returns>Task</returns>
    [LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]
    public async Task FunctionHandler(SNSEvent snsEvent, ILambdaContext context)
    {
        var logger = _serviceProvider.GetRequiredService<ILogger<SnsEventHandler>>();
        var userService = _serviceProvider.GetRequiredService<IUserService>();

        logger.LogInformation("Processing {RecordCount} SNS records", snsEvent.Records.Count);

        foreach (var record in snsEvent.Records)
        {
            try
            {
                logger.LogInformation("Processing SNS record: {MessageId}", record.Sns.MessageId);
                logger.LogInformation("SNS Message: {Message}", record.Sns.Message);

                // Handle different types of user events
                await HandleUserEvent(record.Sns.Message, logger, userService);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing SNS record: {MessageId}", record.Sns.MessageId);
                throw; // Re-throw to ensure the event is retried
            }
        }

        logger.LogInformation("Successfully processed all SNS records");
    }

    private async Task HandleUserEvent(string eventData, ILogger logger, IUserService userService)
    {
        try
        {
            // Try to determine the event type from the message
            var eventJson = JsonDocument.Parse(eventData);
            
            if (eventJson.RootElement.TryGetProperty("Source", out var sourceElement))
            {
                var source = sourceElement.GetString();
                logger.LogInformation("Received event from source: {Source}", source);

                switch (source)
                {
                    case "AuthService":
                        logger.LogInformation("Processing authentication event from AuthService");
                        await userService.HandleUserRegisteredEventAsync(eventData);
                        break;
                    case "UserService":
                        logger.LogInformation("Processing user service event");
                        // TODO: Handle user service events (e.g., user profile updates)
                        break;
                    default:
                        logger.LogInformation("Unknown event source: {Source}", source);
                        break;
                }
            }
            else
            {
                logger.LogInformation("Event data does not contain Source property");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling user event: {EventData}", eventData);
            throw;
        }
    }
}
