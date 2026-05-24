using Microsoft.EntityFrameworkCore;
using TicketScraper.Shared;
using TicketScraper.Shared.Models; 

namespace TicketScraper.TrackingService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<TicketRequest> TicketRequests { get; set; }
        public DbSet<TicketScanResult> TicketScanResults { get; set; }
    }
}
