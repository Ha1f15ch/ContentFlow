namespace LazyAlexator;

/// <summary>
/// Диспетчер запросов и событий.
/// Контроллеры и обработчики отправляют команды через этот интерфейс и не знают конкретные классы handlers.
/// </summary>
public interface IMediator
{
    /// <summary>
    /// Отправляет запрос и возвращает результат его обработчика.
    /// Перед обработчиком выполняются зарегистрированные <see cref="IPipelineBehavior{TRequest,TResponse}"/>.
    /// </summary>
    /// <typeparam name="TResponse">Тип ответа.</typeparam>
    /// <param name="request">Запрос.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат обработчика.</returns>
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отправляет команду без возвращаемого значения.
    /// </summary>
    /// <param name="request">Команда.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    Task Send(IRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Публикует событие всем его обработчикам.
    /// Обработчики вызываются по очереди. Если обработчиков нет, метод завершается без ошибки.
    /// </summary>
    /// <param name="notification">Событие.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    Task Publish(INotification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Публикует событие известного типа всем его обработчикам.
    /// </summary>
    /// <typeparam name="TNotification">Тип события.</typeparam>
    /// <param name="notification">Событие.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
        where TNotification : INotification;
}
