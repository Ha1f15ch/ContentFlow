namespace LazyAlexator;

/// <summary>
/// Обработчик события <typeparamref name="TNotification"/>.
/// На одно событие может быть зарегистрировано несколько обработчиков.
/// </summary>
/// <typeparam name="TNotification">Тип события.</typeparam>
public interface INotificationHandler<in TNotification>
    where TNotification : INotification
{
    /// <summary>
    /// Обрабатывает опубликованное событие.
    /// </summary>
    /// <param name="notification">Событие.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    Task Handle(TNotification notification, CancellationToken cancellationToken);
}
