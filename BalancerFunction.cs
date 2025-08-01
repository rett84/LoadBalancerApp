using System;
using System.Security.Cryptography.Xml;
using System.Threading.Tasks;

using Azure;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.Resources;
using Azure.ResourceManager.AppService;
using Microsoft.Azure.Functions.Worker;


using Microsoft.Extensions.Logging;


namespace LoadBalancerApp
{
    class BalancerFunction
    {
        private readonly ILogger _logger;

        public BalancerFunction(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<BalancerFunction>();
        }

        [Function(nameof(BalancerFunction))]
        [FixedDelayRetry(5, "00:00:10")]
        public static async Task Run([TimerTrigger("0 0 */4 * * *")] TimerInfo timerInfo, FunctionContext context)
        {
            var logger = context.GetLogger(nameof(BalancerFunction));
            logger.LogInformation($"Function Ran. Next timer schedule = {timerInfo.ScheduleStatus?.Next}");

            string clientId = Environment.GetEnvironmentVariable("clientID") ?? "";
            string clientSecret = Environment.GetEnvironmentVariable("clientSecret") ?? "";
            string tenantID = Environment.GetEnvironmentVariable("tenantID") ?? "";
            string resourceGroupName = "IOT";
            string functionAppName1 = "funcapplrettore";
            string functionAppName2 = "funcapplrettore1";

            var subscription = await new ArmClient(new ClientSecretCredential(tenantID, clientId, clientSecret)).GetDefaultSubscriptionAsync();
            var resourceGroup = await subscription.GetResourceGroups().GetAsync(resourceGroupName);

            var functionApp1 = await resourceGroup.Value.GetWebSiteAsync(functionAppName1);
            var functionApp2 = await resourceGroup.Value.GetWebSiteAsync(functionAppName2);

            string statusf1 = functionApp1.Value.Data.State;
            string statusf2 = functionApp2.Value.Data.State;

            if ((statusf1 == "Running" || statusf1 == "Disabled") && statusf2 != "Disabled")
            {
                Console.WriteLine("Stopping Function App 1... and Starting 2");
                await functionApp1.Value.StopAsync();
                await functionApp2.Value.StartAsync();
                Console.WriteLine("Function App stopped.");
            }
            else if ((statusf2 == "Running" || statusf2 == "Disabled") && statusf1 != "Disabled")
            {
                Console.WriteLine("Stopping Function App 2...and Starting 1");
                await functionApp2.Value.StopAsync();
                await functionApp1.Value.StartAsync();
                Console.WriteLine("Function App stopped.");
            }
        }
    }
}

