using System.Threading.Tasks;

namespace CommerceHub.API.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message);
}
