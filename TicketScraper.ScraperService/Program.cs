using Microsoft.EntityFrameworkCore;
using TicketScraper.ScraperService;
using TicketScraper.TrackingService.Data; // AppDbContext'in bulunduğu yer

var builder = Host.CreateApplicationBuilder(args);

// İŞTE EKSİK OLAN VE HATAYI ÇÖZECEK OLAN KISIM BURASI
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Worker servisimizi arka plan görevi olarak ekliyoruz
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();