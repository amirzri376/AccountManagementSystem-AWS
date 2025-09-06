using Amazon.Lambda.TestUtilities;
using Amazon.Lambda.APIGatewayEvents;
using Xunit;
using UserService.Lambda.Functions;
using UserService.Lambda.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using UserService.Lambda.Data;
using Amazon.SimpleNotificationService;
using System.Net.Http;

namespace UserService.Lambda.Tests
{
    public class RegisterUserControllerTests
    {
        [Fact]
        public async Task TestRegisterUserController()
        {
            // Arrange
            var services = new ServiceCollection();
            
            // Configure services for testing
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=UserServiceDb;Trusted_Connection=true;MultipleActiveResultSets=true",
                    ["Okta:OrgUrl"] = "https://dev-12345.okta.com",
                    ["Okta:ApiToken"] = "test-token",
                    ["AWS:SNS:UserEventsTopicArn"] = "arn:aws:sns:us-east-1:123456789012:user-events-dev",
                    ["AWS:Region"] = "us-east-1"
                })
                .Build();

            // Add services
            services.AddSingleton<IConfiguration>(configuration);
            
            // Use in-memory database for testing
            services.AddDbContext<UserDbContext>(options =>
                options.UseInMemoryDatabase("TestDb"), ServiceLifetime.Transient);

            // Mock SNS client
            services.AddSingleton<IAmazonSimpleNotificationService>(provider =>
            {
                // You can use a mock here or real SNS client
                var region = Amazon.RegionEndpoint.GetBySystemName("us-east-1");
                return new AmazonSimpleNotificationServiceClient(region);
            });

            // Mock HTTP client for Okta
            services.AddHttpClient("Okta", client =>
            {
                client.BaseAddress = new Uri("https://dev-12345.okta.com");
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("SSWS", "test-token");
            });

            // Add the service
            services.AddTransient<IUserService, UserService.Lambda.Services.UserService>();

            var serviceProvider = services.BuildServiceProvider();

            // Create controller instance
            var controller = new RegisterUserController(
                serviceProvider.GetRequiredService<IUserService>(),
                serviceProvider.GetRequiredService<ILogger<RegisterUserController>>()
            );

            // Create test request
            var request = new AccountManagement.Shared.DTOs.RegisterRequest
            {
                Username = "testuser",
                Email = "test@example.com",
                Password = "TestPassword123!",
                FirstName = "Test",
                LastName = "User"
            };

            // Act
            var result = await controller.RegisterUser(request);

            // Assert
            Assert.NotNull(result);
            // Note: This test will fail on Okta API call unless you have valid credentials
            // For local testing, you might want to mock the Okta API calls
        }
    }
}


