using Amazon.Lambda.AspNetCoreServer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace UserService.Lambda;

/// <summary>
/// ASP.NET Core Lambda entry point for API Gateway
/// </summary>
public class LambdaEntryPoint : APIGatewayProxyFunction
{
    /// <summary>
    /// Initialize the ASP.NET Core WebHost with the Startup class.
    /// </summary>
    /// <param name="builder"></param>
    protected override void Init(IWebHostBuilder builder)
    {
        try
        {
            // Add logging to see what's happening
            builder.ConfigureLogging(logging =>
            {
                logging.AddConsole();
                logging.SetMinimumLevel(LogLevel.Debug);
            });
            
            builder.UseStartup<Startup>();
        }
        catch (Exception ex)
        {
            // Log any startup errors
            Console.WriteLine($"Error during Lambda initialization: {ex}");
            throw;
        }
    }
}
