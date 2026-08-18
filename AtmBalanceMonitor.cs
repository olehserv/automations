using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

// Configuration - REPLACE THESE VALUES
const string TELEGRAM_BOT_TOKEN = "YOUR_TELEGRAM_BOT_TOKEN";
const string TELEGRAM_CHAT_ID = "YOUR_CHAT_ID";
const string API_URL = "https://shitcoins.club/atms/getAtmsData";
const int POLL_INTERVAL_MINUTES = 1;

// Configure JSON serializer options
var jsonOptions = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true,
    TypeInfoResolver = new DefaultJsonTypeInfoResolver()
};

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
            var atms = JsonSerializer.Deserialize<Atm[]>(jsonString, jsonOptions);
            
            if (atms == null || atms.Length == 0)
            {
                Console.WriteLine("No data received");
                await Task.Delay(POLL_INTERVAL_MINUTES * 60 * 1000);
                continue;
            }
            
            foreach (var atm in atms)
            {
                if (monitoredAtmIds.Contains(atm.id))
                {
                    var currentBalance = atm.balances?.UAH ?? 0.0;
                    
                    if (previousBalances.TryGetValue(atm.id, out var prevBalance))
                    {
                        if (currentBalance > prevBalance)
                        {
                            var increase = currentBalance - prevBalance;
                            var message = 
                                "🚀 *ATM " + atm.id + " UAH Balance Increased!* 🚀\n\n" +
                                "📍 *Location:* " + atm.location.city + ", " + atm.location.place + "\n" +
                                "💰 *Previous Balance:* " + prevBalance + " UAH\n" +
                                "💰 *Current Balance:* " + currentBalance + " UAH\n" +
                                "⬆️ *Increase:* +" + increase + " UAH\n" +
                                "🕒 *Time:* " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC";
                            
                            await SendTelegramNotification(message);
                        }
                    }
                    
                    previousBalances[atm.id] = currentBalance;
                    Console.WriteLine("  ATM " + atm.id + ": UAH Balance = " + currentBalance);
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

// Data model classes
public class Atm
{
    public int id { get; set; }
    public bool is_enabled { get; set; }
    public long last_seen { get; set; }
    public string currency_code { get; set; }
    public string currency_symbol { get; set; }
    public int is_cash_available { get; set; }
    public int is_crypto_available { get; set; }
    public Limits limits { get; set; }
    public Location location { get; set; }
    public Prices prices { get; set; }
    public Balances balances { get; set; }
}

public class Limits
{
    public object daily { get; set; }
    public object buy { get; set; }
    public object sell { get; set; }
}

public class Location
{
    public string latitude { get; set; }
    public string longitude { get; set; }
    public string country { get; set; }
    public string city { get; set; }
    public string place { get; set; }
}

public class Prices
{
    public double bitcoin_sell_price { get; set; }
    public double bitcoin_buy_price { get; set; }
    public double bitcoin_sell_flat_fee { get; set; }
    public double bitcoin_buy_flat_fee { get; set; }
}

public class Balances
{
    public double? PLN { get; set; }
    public double? USD { get; set; }
    public double? EUR { get; set; }
    public double? GBP { get; set; }
    public double? RON { get; set; }
    public double? BGN { get; set; }
    public double? TRY { get; set; }
    public double? HRK { get; set; }
    public double? UAH { get; set; }
    public double? HUF { get; set; }
    public double? PEN { get; set; }
    public double? CLP { get; set; }
    public double? BAM { get; set; }
    public double? ZAR { get; set; }
    public double? BRL { get; set; }
    public double? MKD { get; set; }
    public double? CZK { get; set; }
    public double? CHF { get; set; }
}