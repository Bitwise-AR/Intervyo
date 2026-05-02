using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace SubscriptionService.Services;

public class RabbitMQPublisher : IDisposable
{
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private IChannel? _channel;
    private Task? _initTask;

    public RabbitMQPublisher(IConfiguration configuration)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    private async Task InitializeAsync()
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "localhost",
            Port = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = _configuration["RabbitMQ:UserName"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest"
        };
        _connection = await factory.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();

        await _channel.QueueDeclareAsync(queue: "subscription_events", durable: false, exclusive: false, autoDelete: false, arguments: null);
    }

    public async Task PublishAsync<T>(T message, string routingKey = "")
    {
        if (_initTask == null)
        {
            _initTask = InitializeAsync();
        }
        await _initTask;

        if (_channel == null)
        {
            throw new InvalidOperationException("Failed to initialize RabbitMQ channel.");
        }

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var props = new BasicProperties();
        await _channel.BasicPublishAsync(exchange: "", routingKey: "subscription_events", mandatory: false, basicProperties: props, body: body);
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}