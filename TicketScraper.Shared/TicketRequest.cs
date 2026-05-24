using System;

namespace TicketScraper.Shared.Models
{
    public class TicketRequest
    {
        public int Id { get; set; }
        public string FromLocation { get; set; } = null!;
        public string ToLocation { get; set; } = null!;
        public DateTime TravelDate { get; set; } // Başlangıç Tarihi
        public DateTime? EndDate { get; set; }   // Bitiş Tarihi (Opsiyonel)
        public string UserContact { get; set; } = null!;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
