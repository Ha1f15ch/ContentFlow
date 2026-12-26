namespace LazyAlexator;

/// <summary>
/// Обработчик запроса <typeparamref name="TRequest"/> с ответом <typeparamref name="TResponse"/>.
/// </summary>
/// <typeparam name="TRequest">Тип запроса.</typeparam>
/// <typeparam name="TResponse">Тип ответа.</typeparam>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    /// <summary>
    /// Выполняет запрос и возвращает результат.
    /// </summary>
    /// <param name="request">Запрос для обработки.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат обработки запроса.</returns>
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Обработчик команды без возвращаемого значения.
/// </summary>
/// <typeparam name="TRequest">Тип команды.</typeparam>
public interface IRequestHandler<in TRequest> : IRequestHandler<TRequest, Unit>
    where TRequest : IRequest
{
    /// <summary>
    /// Выполняет команду.
    /// </summary>
    /// <param name="request">Команда для обработки.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    new Task Handle(TRequest request, CancellationToken cancellationToken);

    /// <inheritdoc />
    async Task<Unit> IRequestHandler<TRequest, Unit>.Handle(TRequest request, CancellationToken cancellationToken)
    {
        await Handle(request, cancellationToken);
        return Unit.Value;
    }
}
