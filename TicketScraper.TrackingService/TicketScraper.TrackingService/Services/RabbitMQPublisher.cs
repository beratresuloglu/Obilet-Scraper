using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using TicketScraper.Shared.Models; // Yeni Shared kütüphaneni buraya tanıtıyoruz

namespace TicketScraper.TrackingService.Services
{
    public class RabbitMQPublisher
    {
        // Metodu async Task yaptık ve metot ismine Async ekledik
        public async Task PublishTicketRequestAsync(TicketRequest request)
        {
            var factory = new ConnectionFactory() { HostName = "localhost" };

            // CreateConnection yerine CreateConnectionAsync kullanıyoruz
            using var connection = await factory.CreateConnectionAsync();
            using var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(queue: "ticket_queue",
                                 durable: true,
                                 exclusive: false,
                                 autoDelete: false,
                                 arguments: null);

            var message = JsonSerializer.Serialize(request);
            var body = Encoding.UTF8.GetBytes(message);

            // BasicPublish yerine PublishAsync kullanıyoruz
            await channel.BasicPublishAsync(exchange: "",
                                 routingKey: "ticket_queue",
                                 body: body);
        }
    }
}