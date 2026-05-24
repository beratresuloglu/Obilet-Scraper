using Microsoft.AspNetCore.Mvc;
using TicketScraper.TrackingService.Data;
using TicketScraper.Shared.Models; // Yeni Shared kütüphaneni buraya tanıtıyoruz
using TicketScraper.TrackingService.Services;
using Microsoft.EntityFrameworkCore;

namespace TicketScraper.TrackingService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TicketsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly RabbitMQPublisher _publisher;

        public TicketsController(AppDbContext context, RabbitMQPublisher publisher)
        {
            _context = context;
            _publisher = publisher;
        }

        [HttpPost]
        public async Task<IActionResult> CreateTicketRequest(TicketRequest request)
        {
            // 1. Veritabanına kaydet
            _context.TicketRequests.Add(request);
            await _context.SaveChangesAsync();

            // 2. RabbitMQ'ya haber ver (Scraper Service bunu okuyacak)
            await _publisher.PublishTicketRequestAsync(request);
            return Ok(new { message = "Takip isteği alındı ve kuyruğa eklendi!" });
        }

        [HttpGet("results")]
        public async Task<IActionResult> GetResults([FromQuery] string from, [FromQuery] string to, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate, [FromQuery] DateTime? scannedAfter)
        {
            try
            {
                var query = _context.TicketScanResults
                    .Where(x => x.FromLocation.ToLower() == from.ToLower()
                             && x.ToLocation.ToLower() == to.ToLower()
                             && x.TravelDate.Date >= startDate.Date
                             && x.TravelDate.Date <= endDate.Date);

                // --- SİHİRLİ FİLTRE: Sadece butona basıldıktan SONRA eklenen yeni kayıtları getir ---
                if (scannedAfter.HasValue)
                {
                    // JavaScript'ten gelen saati UTC'ye çevirip veritabanındaki kayıt zamanıyla kıyaslıyoruz
                    var utcScannedAfter = scannedAfter.Value.ToUniversalTime();
                    query = query.Where(x => x.ScannedAt >= utcScannedAfter);
                }

                // EF Core GroupBy hatalarını önlemek için veriyi önce RAM'e alıp sonra grupluyoruz
                var results = await query.OrderByDescending(x => x.ScannedAt).ToListAsync();

                var groupedResults = results
                    .GroupBy(x => x.TravelDate.Date)
                    .Select(g => new
                    {
                        date = g.Key.ToString("yyyy-MM-dd"), // UI'ın beklediği "date" formatı
                        count = g.First().AvailableSeferCount // UI'ın beklediği "count" değeri
                    })
                    .ToList();

                return Ok(groupedResults);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Veritabanı hatası: {ex.Message}");
            }
        }
    }
}