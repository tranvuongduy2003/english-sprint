using System.Threading.Channels;
using EnglishSprint.Application.Abstractions.IntegrationEvents;

namespace EnglishSprint.Infrastructure.IntegrationEvents;

public sealed class ChannelIntegrationEventPublisher(Channel<QueuedIntegrationEvent> channel)
    : IIntegrationEventPublisher
{
    public ValueTask PublishAsync(
        IIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default) =>
        channel.Writer.WriteAsync(new QueuedIntegrationEvent(integrationEvent), cancellationToken);
}
