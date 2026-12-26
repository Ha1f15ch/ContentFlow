namespace LazyAlexator;

/// <summary>
/// Поведение конвейера вокруг обработчика запроса.
/// Можно логировать, проверять данные или прерывать выполнение до вызова <paramref name="next"/>.
/// </summary>
/// <typeparam name="TRequest">Тип запроса.</typeparam>
/// <typeparam name="TResponse">Тип ответа.</typeparam>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    /// <summary>
    /// Выполняет шаг конвейера.
    /// </summary>
    /// <param name="request">Текущий запрос.</param>
    /// <param name="next">Следующий шаг конвейера.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат обработки запроса.</returns>
    Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken);
}
