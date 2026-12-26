namespace LazyAlexator;

/// <summary>
/// Следующий шаг конвейера: либо очередное поведение, либо сам обработчик запроса.
/// </summary>
/// <typeparam name="TResponse">Тип ответа.</typeparam>
/// <returns>Результат следующего шага.</returns>
public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();
