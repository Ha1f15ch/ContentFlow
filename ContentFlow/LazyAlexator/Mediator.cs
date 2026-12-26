using System.Collections.Concurrent;
using LazyAlexator.Internal;
using Microsoft.Extensions.DependencyInjection;

namespace LazyAlexator;

/// <summary>
/// Реализация диспетчера: находит обработчик в DI, прогоняет конвейер и публикует события.
/// </summary>
public sealed class Mediator : IMediator
{
    /// <summary>
    /// Кэш обёрток запросов по типу запроса, чтобы не создавать generic-типы на каждый вызов.
    /// </summary>
    private static readonly ConcurrentDictionary<Type, RequestHandlerWrapper> RequestWrappers = new();

    /// <summary>
    /// Кэш обёрток событий по типу события.
    /// </summary>
    private static readonly ConcurrentDictionary<Type, NotificationHandlerWrapper> NotificationWrappers = new();

    /// <summary>
    /// Контейнер, из которого берутся обработчики и поведения конвейера.
    /// </summary>
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Создаёт диспетчер поверх текущего DI-контейнера.
    /// </summary>
    /// <param name="serviceProvider">Провайдер сервисов приложения.</param>
    public Mediator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc />
    public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = RequestWrappers.GetOrAdd(request.GetType(), CreateRequestWrapper<TResponse>);
        var response = await wrapper.Handle(request, this, cancellationToken);
        return (TResponse)response!;
    }

    /// <inheritdoc />
    public Task Send(IRequest request, CancellationToken cancellationToken = default)
    {
        return Send<Unit>(request, cancellationToken);
    }

    /// <inheritdoc />
    public Task Publish(INotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        var wrapper = NotificationWrappers.GetOrAdd(notification.GetType(), CreateNotificationWrapper);
        return wrapper.Handle(notification, this, cancellationToken);
    }

    /// <inheritdoc />
    public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
        where TNotification : INotification
    {
        return PublishCore(notification, cancellationToken);
    }

    /// <summary>
    /// Находит единственный обработчик запроса и выполняет его через конвейер поведений.
    /// </summary>
    /// <typeparam name="TRequest">Тип запроса.</typeparam>
    /// <typeparam name="TResponse">Тип ответа.</typeparam>
    /// <param name="request">Запрос.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат обработчика.</returns>
    internal async Task<TResponse> SendCore<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>
    {
        var handlers = _serviceProvider.GetServices<IRequestHandler<TRequest, TResponse>>().ToList();

        if (handlers.Count == 0)
        {
            throw new InvalidOperationException(
                $"Не найден обработчик для запроса {typeof(TRequest).Name}.");
        }

        if (handlers.Count > 1)
        {
            throw new InvalidOperationException(
                $"Для запроса {typeof(TRequest).Name} зарегистрировано несколько обработчиков.");
        }

        var handler = handlers[0];
        RequestHandlerDelegate<TResponse> next = () => handler.Handle(request, cancellationToken);

        var behaviors = _serviceProvider.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse();
        foreach (var behavior in behaviors)
        {
            var currentNext = next;
            next = () => behavior.Handle(request, currentNext, cancellationToken);
        }

        return await next();
    }

    /// <summary>
    /// Вызывает все обработчики события по очереди.
    /// </summary>
    /// <typeparam name="TNotification">Тип события.</typeparam>
    /// <param name="notification">Событие.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    internal async Task PublishCore<TNotification>(TNotification notification, CancellationToken cancellationToken)
        where TNotification : INotification
    {
        ArgumentNullException.ThrowIfNull(notification);

        var handlers = _serviceProvider.GetServices<INotificationHandler<TNotification>>();
        foreach (var handler in handlers)
        {
            await handler.Handle(notification, cancellationToken);
        }
    }

    /// <summary>
    /// Создаёт типизированную обёртку запроса.
    /// </summary>
    /// <typeparam name="TResponse">Тип ответа, который ожидает вызывающий код.</typeparam>
    /// <param name="requestType">Фактический тип запроса.</param>
    /// <returns>Обёртка для этого типа запроса.</returns>
    private static RequestHandlerWrapper CreateRequestWrapper<TResponse>(Type requestType)
    {
        var responseType = typeof(TResponse);
        var wrapperType = typeof(RequestHandlerWrapper<,>).MakeGenericType(requestType, responseType);
        return (RequestHandlerWrapper)Activator.CreateInstance(wrapperType)!;
    }

    /// <summary>
    /// Создаёт типизированную обёртку события.
    /// </summary>
    /// <param name="notificationType">Фактический тип события.</param>
    /// <returns>Обёртка для этого типа события.</returns>
    private static NotificationHandlerWrapper CreateNotificationWrapper(Type notificationType)
    {
        var wrapperType = typeof(NotificationHandlerWrapper<>).MakeGenericType(notificationType);
        return (NotificationHandlerWrapper)Activator.CreateInstance(wrapperType)!;
    }
}
