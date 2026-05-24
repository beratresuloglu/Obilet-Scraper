using Microsoft.AspNetCore.Mvc;
using TicketScraper.Shared.Models;
using TicketScraper.TrackingService.Services;

namespace TicketScraper.TrackingService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WhatsAppController : ControllerBase
    {
        private readonly RabbitMQPublisher _publisher;

        public WhatsAppController(RabbitMQPublisher publisher)
        {
            _publisher = publisher;
        }

        // Twilio, WhatsApp mesajlarını bu adrese POST edecektir
        [HttpPost("receive")]
        public async Task<IActionResult> ReceiveMessage([FromForm] string Body, [FromForm] string From)
        {
            try
            {
                // Body: Kullanıcının yazdığı mesaj (Örn: "Sakarya Ankara 2026-04-29")
                // From: Kullanıcının WhatsApp numarası (Örn: "whatsapp:+905551234567")

                var parts = Body.Trim().Split(' ');

                if (parts.Length < 3)
                {
                    // Format hatalıysa direkt WhatsApp'tan cevap dön
                    return Content("<Response><Message>Hatalı format! Lütfen şu şekilde yazın: Nereden Nereye YYYY-AA-GG\nÖrn: Sakarya Ankara 2026-04-29</Message></Response>", "application/xml");
                }

                var request = new TicketRequest
                {
                    FromLocation = parts[0],
                    ToLocation = parts[1],
                    TravelDate = DateTime.Parse(parts[2]),
                    UserContact = From, // Telefon numarasını kaydediyoruz ki bilet bulununca buraya yazalım!
                    IsActive = true
                };

                // İsteği RabbitMQ'ya fırlat
                await _publisher.PublishTicketRequestAsync(request);

                // Kullanıcıya WhatsApp'tan "İşleme alındı" mesajı dön
                string successMsg = $"<Response><Message>⏳ Talebiniz alındı! Botumuz {request.FromLocation} -> {request.ToLocation} ({parts[2]}) biletlerini aramaya başlıyor...</Message></Response>";
                return Content(successMsg, "application/xml");
            }
            catch (Exception)
            {
                return Content("<Response><Message>Bir hata oluştu. Lütfen tarih formatının doğru olduğundan emin olun (Örn: 2026-04-29).</Message></Response>", "application/xml");
            }
        }
    }
}