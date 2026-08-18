using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

// Configuration - REPLACE THESE VALUES
const string TELEGRAM_BOT_TOKEN = "YOUR_TELEGRAM_BOT_TOKEN";
const string TELEGRAM_CHAT_ID = "YOUR_CHAT_ID";
const string API_URL = "https://shitcoins.club/atms/getAtmsData";
const int POLL_INTERVAL_MINUTES = 1;

// ATM IDs to monitor
var monitoredAtmIds = new HashSet<int> { 1397, 1224 };

// Store previous balances
var previousBalances = new Dictionary<int, double>();

// HTTP Clients
using var httpClient = new HttpClient();
using var telegramClient = new HttpClient();

Console.WriteLine("ATM Balance Monitor started...");
Console.WriteLine("Monitoring ATMs: " + string.Join(", ", monitoredAtmIds));

// Start monitoring
await MonitorAsync();

async Task MonitorAsync()
{
    while (true)
    {
        try
        {
            Console.WriteLine($"\n[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] Fetching data...");
            
            var response = await httpClient.GetAsync(API_URL);
            var jsonString = await response.Content.ReadAsStringAsync();
            
            // Parse using JsonNode to avoid reflection issues
            var jsonArray = JsonNode.Parse(jsonString)?.AsArray();
            
            if (jsonArray == null || jsonArray.Count == 0)
            {
                Console.WriteLine("No data received");
                await Task.Delay(POLL_INTERVAL_MINUTES * 60 * 1000);
                continue;
            }
            
            foreach (var atmNode in jsonArray)
            {
                var atmId = atmNode["id"]?.GetValue<int>() ?? 0;
                
                if (monitoredAtmIds.Contains(atmId))
                {
                    var balancesNode = atmNode["balances"];
                    var currentBalance = balancesNode?["UAH"]?.GetValue<double>() ?? 0.0;
                    
                    var locationNode = atmNode["location"];
                    var city = locationNode?["city"]?.GetValue<string>() ?? "Unknown";
                    var place = locationNode?["place"]?.GetValue<string>() ?? "Unknown";
                    
                    if (previousBalances.TryGetValue(atmId, out var prevBalance))
                    {
                        if (currentBalance > prevBalance)
                        {
                            var increase = currentBalance - prevBalance;
                            var message = 
                                "🚀 *ATM " + atmId + " UAH Balance Increased!* 🚀\n\n" +
                                "📍 *Location:* " + city + ", " + place + "\n" +
                                "💰 *Previous Balance:* " + prevBalance + " UAH\n" +
                                "💰 *Current Balance:* " + currentBalance + " UAH\n" +
                                "⬆️ *Increase:* +" + increase + " UAH\n" +
                                "🕒 *Time:* " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC";
                            
                            await SendTelegramNotification(message);
                        }
                    }
                    
                    previousBalances[atmId] = currentBalance;
                    Console.WriteLine("  ATM " + atmId + ": UAH Balance = " + currentBalance);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
        
        await Task.Delay(POLL_INTERVAL_MINUTES * 60 * 1000);
    }
}

async Task SendTelegramNotification(string message)
{
    try
    {
        var url = "https://api.telegram.org/bot" + TELEGRAM_BOT_TOKEN + "/sendMessage";
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("chat_id", TELEGRAM_CHAT_ID),
            new KeyValuePair<string, string>("text", message),
            new KeyValuePair<string, string>("parse_mode", "Markdown")
        });
        
        var response = await telegramClient.PostAsync(url, content);
        var responseText = await response.Content.ReadAsStringAsync();
        
        if (response.IsSuccessStatusCode)
        {
            Console.WriteLine("  Telegram notification sent successfully!");
        }
        else
        {
            Console.WriteLine("  Failed to send Telegram notification: " + response.StatusCode + " - " + responseText);
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("  Error sending Telegram notification: " + ex.Message);
    }
}