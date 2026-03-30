using System.Text;
using System.Text.Json;
using CommerceHub.API.Configuration;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CommerceHub.API.Messaging;

public sealed class RabbitMqPublisher : IMessagePublisher, IDisposable
{
    private readonly RabbitMqSettings _settings;
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private bool _disposed;

    public RabbitMqPublisher(IOptions<RabbitMqSettings> options)
    {
        _settings = options.Value;

        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            UserName = _settings.UserName,
            Password = _settings.Password
        };

        _connection = factory.CreateConnectionAsync(CancellationToken.None).GetAwaiter().GetResult();
        _channel = _connection.CreateChannelAsync(cancellationToken: CancellationToken.None).GetAwaiter().GetResult();

        _channel.ExchangeDeclareAsync(
                exchange: _settings.ExchangeName,
                type: ExchangeType.Direct,
                durable: true,
                autoDelete: false,
                arguments: null,
                passive: false,
                noWait: false,
                cancellationToken: CancellationToken.None)
            .GetAwaiter().GetResult();

        _channel.QueueDeclareAsync(
                queue: _settings.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                passive: false,
                noWait: false,
                cancellationToken: CancellationToken.None)
            .GetAwaiter().GetResult();

        _channel.QueueBindAsync(
                queue: _settings.QueueName,
                exchange: _settings.ExchangeName,
                routingKey: _settings.RoutingKey,
                arguments: null,
                noWait: false,
                cancellationToken: CancellationToken.None)
            .GetAwaiter().GetResult();
    }

    public async Task PublishAsync<T>(T message)
    {
        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        await _channel.BasicPublishAsync(
            exchange: _settings.ExchangeName,
            routingKey: _settings.RoutingKey,
            body: body);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _channel.CloseAsync(cancellationToken: CancellationToken.None).GetAwaiter().GetResult();
        _connection.CloseAsync(cancellationToken: CancellationToken.None).GetAwaiter().GetResult();

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
