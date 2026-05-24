using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TicketScraper.Shared
{
    public class TicketScanResult
    {
        public int Id { get; set; }
        public string FromLocation { get; set; } = string.Empty;
        public string ToLocation { get; set; } = string.Empty;
        public DateTime TravelDate { get; set; }
        public int AvailableSeferCount { get; set; }
        public DateTime ScannedAt { get; set; }
    }
}
