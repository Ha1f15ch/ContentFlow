namespace LazyAlexator.Internal;

/// <summary>
/// Обёртка, которая приводит объект запроса к конкретному типу и вызывает типизированный Send.
/// </summary>
internal abstract class RequestHandlerWrapper
{
    /// <summary>
    /// Выполняет запрос и возвращает результат как object.
    /// </summary>
    /// <param name="request">Запрос.</param>
    /// <param name="mediator">Диспетчер, который запускает конвейер и обработчик.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат обработчика.</returns>
    public abstract Task<object?> Handle(object request, Mediator mediator, CancellationToken cancellationToken);
}

/// <summary>
/// Типизированная обёртка для пары запрос-ответ.
/// </summary>
/// <typeparam name="TRequest">Тип запроса.</typeparam>
/// <typeparam name="TResponse">Тип ответа.</typeparam>
internal sealed class RequestHandlerWrapper<TRequest, TResponse> : RequestHandlerWrapper
    where TRequest : IRequest<TResponse>
{
    /// <inheritdoc />
    public override async Task<object?> Handle(object request, Mediator mediator, CancellationToken cancellationToken)
    {
        return await mediator.SendCore<TRequest, TResponse>((TRequest)request, cancellationToken);
    }
}
