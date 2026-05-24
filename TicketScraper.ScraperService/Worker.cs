using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TicketScraper.Shared;
using TicketScraper.Shared.Models;
using TicketScraper.TrackingService.Data;

namespace TicketScraper.ScraperService;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly Dictionary<string, string> _cityIds = new Dictionary<string, string>
{
    { "adana", "348" },
    { "adiyaman", "352" },
    { "afyon", "353" },
    { "agri", "354" },
    { "aksaray", "414" },
    { "amasya", "355" },
    { "ankara", "356" },
    { "antalya", "357" },
    { "ardahan", "421" },
    { "artvin", "358" },
    { "aydin", "359" },
    { "balikesir", "360" },
    { "bartin", "420" },
    { "batman", "418" },
    { "bayburt", "415" },
    { "bilecik", "361" },
    { "bingol", "422" },
    { "bitlis", "363" },
    { "bolu", "364" },
    { "burdur", "365" },
    { "bursa", "366" },
    { "canakkale", "367" },
    { "cankiri", "368" },
    { "corum", "369" },
    { "denizli", "370" },
    { "diyarbakir", "371" },
    { "duzce", "427" },
    { "edirne", "372" },
    { "elazig", "373" },
    { "erzincan", "374" },
    { "erzurum", "375" },
    { "eskisehir", "376" },
    { "gaziantep", "377" },
    { "giresun", "378" },
    { "gumushane", "379" },
    { "hakkari", "380" },
    { "hatay", "430" },
    { "igdir", "422" },
    { "isparta", "381" },
    { "istanbul anadolu", "350" },
    { "istanbul avrupa", "349" },
    { "izmir", "383" },
    { "kahramanmaras", "393" },
    { "karabuk", "424" },
    { "karaman", "416" },
    { "kars", "384" },
    { "kastamonu", "385" },
    { "kayseri", "386" },
    { "kilis", "425" },
    { "kirikkale", "417" },
    { "kirklareli", "387" },
    { "kirsehir", "388" },
    { "kocaeli", "429" },
    { "konya", "389" },
    { "kutahya", "390" },
    { "malatya", "391" },
    { "manisa", "392" },
    { "mardin", "394" },
    { "mersin", "382" },
    { "mugla", "395" },
    { "mus", "396" },
    { "nevsehir", "397" },
    { "nigde", "398" },
    { "ordu", "399" },
    { "osmaniye", "426" },
    { "rize", "400" },
    { "sakarya", "428" },
    { "samsun", "401" },
    { "siirt", "402" },
    { "sinop", "403" },
    { "sivas", "404" },
    { "sanliurfa", "409" },
    { "sirnak", "419" },
    { "tekirdag", "405" },
    { "tokat", "406" },
    { "trabzon", "407" },
    { "tunceli", "408" },
    { "usak", "410" },
    { "van", "411" },
    { "yalova", "423" },
    { "yozgat", "412" },
    { "zonguldak", "413" }
};

    public Worker(ILogger<Worker> logger, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "localhost" };
        using var connection = await factory.CreateConnectionAsync();
        using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(queue: "ticket_queue", durable: true, exclusive: false, autoDelete: false);

        _logger.LogInformation("[*] Kuyruk dinleniyor. Mesaj bekleniyor...");

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            _logger.LogInformation("[x] Yeni bilet isteği geldi: {0}", message);

            await CheckTicketWithBrowser(message);
        };

        await channel.BasicConsumeAsync(queue: "ticket_queue", autoAck: true, consumer: consumer);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task CheckTicketWithBrowser(string messageJson)
    {
        try
        {
            _logger.LogInformation("JSON Deserializing başlatıldı...");
            var request = JsonSerializer.Deserialize<TicketRequest>(messageJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (request == null) return;

            // --- 💡 YENİ EKLENEN GÜVENLİK VE MANTIK KONTROLÜ ---
            DateTime startDate = request.TravelDate;
            DateTime endDate = request.EndDate ?? request.TravelDate;

            if (startDate > endDate)
            {
                _logger.LogWarning($"Mantıksal Hata: Başlangıç tarihi ({startDate:yyyy-MM-dd}), bitiş tarihinden ({endDate:yyyy-MM-dd}) sonra olamaz. Tarayıcı başlatılmadan işlem iptal ediliyor.");
                return; // Playwright'ı hiç ayağa kaldırmadan metottan çıkıyoruz (Kaynak tasarrufu)
            }
            // ----------------------------------------------------

            _logger.LogInformation("Playwright başlatılıyor...");
            using var playwright = await Playwright.CreateAsync();

            _logger.LogInformation("Chromium Launch ediliyor...");
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });

            var page = await browser.NewPageAsync();
            _logger.LogInformation("Tarayıcı sayfası açıldı.");

            // Tarihleri yukarıda aldığımız için buradaki tanımlamaları sildik, doğrudan döngüye giriyoruz
            for (DateTime date = startDate; date <= endDate; date = date.AddDays(1))
            {
                string from = CleanCityName(request.FromLocation);
                string to = CleanCityName(request.ToLocation);
                string dateStr = date.ToString("yyyy-MM-dd");

                string fromId = _cityIds.ContainsKey(from) ? _cityIds[from] : from;
                string toId = _cityIds.ContainsKey(to) ? _cityIds[to] : to;

                string targetUrl = $"https://www.obilet.com/seferler/{fromId}-{toId}/{dateStr}";
                _logger.LogInformation($"{dateStr} için URL'e gidiliyor: {targetUrl}");

                await page.GotoAsync(targetUrl, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.NetworkIdle,
                    Timeout = 60000
                });

                try
                {
                    _logger.LogInformation("Sayfa yüklendi, reklam engelleri aşılıyor...");
                    await page.WaitForTimeoutAsync(3000);

                    try
                    {
                        await page.Keyboard.PressAsync("Escape");
                        _logger.LogInformation("ESC tuşuna basıldı.");
                        await page.WaitForTimeoutAsync(1000);

                        await page.Mouse.ClickAsync(10, 10);
                        _logger.LogInformation("Ekran dışına tıklandı.");
                        await page.WaitForTimeoutAsync(1000);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogInformation($"Reklam aşma manevrası sırasında hata: {ex.Message}");
                    }
                }
                catch (Exception)
                {
                    _logger.LogInformation("Reklam kapatma sırasında bir sorun oldu, devam ediliyor...");
                }

                try
                {
                    await page.WaitForSelectorAsync("#journey-list", new PageWaitForSelectorOptions { Timeout = 10000 });
                }
                catch (Exception)
                {
                    _logger.LogWarning($"{dateStr} için liste yüklenemedi veya bilet gerçekten yok.");
                }

                try
                {
                    await page.WaitForSelectorAsync("text=KOLTUK SEÇ", new PageWaitForSelectorOptions { Timeout = 10000 });
                }
                catch (Exception)
                {
                    _logger.LogWarning($"{dateStr} için 'Koltuk Seç' butonu bulunamadı.");
                }

                var ticketButtons = page.Locator("text=KOLTUK SEÇ");
                int totalButtons = await ticketButtons.CountAsync();
                int redButtonCount = 0;

                for (int i = 0; i < totalButtons; i++)
                {
                    var button = ticketButtons.Nth(i);

                    var backgroundColor = await button.EvaluateAsync<string>(@"el => {
                        const clickableElement = el.closest('button, a') || el;
                        return window.getComputedStyle(clickableElement).backgroundColor;
                    }");

                    if (IsRedColor(backgroundColor))
                    {
                        redButtonCount++;
                    }
                }

                if (redButtonCount > 0)
                {
                    _logger.LogWarning($"--- BULDUM! {dateStr} tarihinde {redButtonCount} AKTİF (Kırmızı Butonlu) sefer var! ---");
                }
                else
                {
                    _logger.LogInformation($"{dateStr} için aktif (kırmızı) bilet bulunamadı.");
                }

                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                        var scanResult = new TicketScanResult
                        {
                            FromLocation = request.FromLocation,
                            ToLocation = request.ToLocation,
                            TravelDate = DateTime.SpecifyKind(date, DateTimeKind.Utc),
                            AvailableSeferCount = redButtonCount,
                            ScannedAt = DateTime.UtcNow
                        };

                        dbContext.TicketScanResults.Add(scanResult);
                        await dbContext.SaveChangesAsync();

                        _logger.LogInformation($"[✓] {dateStr} sonuçları veritabanına başarıyla kaydedildi.");
                    }
                }
                catch (Exception dbEx)
                {
                    _logger.LogError($"Veritabanı kayıt hatası: {dbEx.Message}");
                }
            }
            await browser.CloseAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError($"BOT HATASI: {ex.Message}");
        }
    }

    private string CleanCityName(string city) =>
        city.ToLower().Replace("ı", "i").Replace("ş", "s").Replace("ğ", "g").Replace("ü", "u").Replace("ö", "o").Replace("ç", "c");

    private bool IsRedColor(string colorStr)
    {
        if (string.IsNullOrEmpty(colorStr)) return false;

        if (colorStr.StartsWith("rgb"))
        {
            try
            {
                var cleanStr = colorStr.Replace("rgb(", "").Replace("rgba(", "").Replace(")", "");
                var parts = cleanStr.Split(',');

                if (parts.Length >= 3)
                {
                    int r = int.Parse(parts[0].Trim());
                    int g = int.Parse(parts[1].Trim());
                    int b = int.Parse(parts[2].Trim());

                    if (r > 150 && g < 100 && b < 100)
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Renk ayrıştırma hatası: {ex.Message}");
            }
        }

        return colorStr.Contains("red") || colorStr.StartsWith("#d") || colorStr.StartsWith("#e");
    }
}