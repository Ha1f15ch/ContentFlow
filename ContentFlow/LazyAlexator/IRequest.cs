namespace LazyAlexator;

/// <summary>
/// Запрос, который возвращает результат типа <typeparamref name="TResponse"/>.
/// </summary>
/// <typeparam name="TResponse">Тип ответа обработчика.</typeparam>
public interface IRequest<out TResponse>
{
}

/// <summary>
/// Команда без возвращаемого значения. Результат такой команды — <see cref="Unit"/>.
/// </summary>
public interface IRequest : IRequest<Unit>
{
}
