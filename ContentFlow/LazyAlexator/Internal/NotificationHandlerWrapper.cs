namespace LazyAlexator.Internal;

/// <summary>
/// Обёртка, которая приводит событие к конкретному типу и вызывает обработчики.
/// </summary>
internal abstract class NotificationHandlerWrapper
{
    /// <summary>
    /// Публикует событие всем обработчикам этого типа.
    /// </summary>
    /// <param name="notification">Событие.</param>
    /// <param name="mediator">Диспетчер, который находит обработчики.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    public abstract Task Handle(object notification, Mediator mediator, CancellationToken cancellationToken);
}

/// <summary>
/// Типизированная обёртка для события <typeparamref name="TNotification"/>.
/// </summary>
/// <typeparam name="TNotification">Тип события.</typeparam>
internal sealed class NotificationHandlerWrapper<TNotification> : NotificationHandlerWrapper
    where TNotification : INotification
{
    /// <inheritdoc />
    public override Task Handle(object notification, Mediator mediator, CancellationToken cancellationToken)
    {
        return mediator.PublishCore((TNotification)notification, cancellationToken);
    }
}
