namespace LazyAlexator;

/// <summary>
/// Пустой результат команды, у которой нет возвращаемого значения.
/// </summary>
public readonly struct Unit : IEquatable<Unit>
{
    /// <summary>
    /// Единственное значение типа Unit.
    /// </summary>
    public static readonly Unit Value = new();

    /// <summary>
    /// Готовая задача с результатом Unit.
    /// </summary>
    public static readonly Task<Unit> Task = System.Threading.Tasks.Task.FromResult(Value);

    /// <inheritdoc />
    public bool Equals(Unit other) => true;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Unit;

    /// <inheritdoc />
    public override int GetHashCode() => 0;

    /// <inheritdoc />
    public override string ToString() => "()";

    /// <summary>
    /// Сравнивает два значения Unit. Они всегда равны.
    /// </summary>
    public static bool operator ==(Unit left, Unit right) => true;

    /// <summary>
    /// Сравнивает два значения Unit. Они никогда не различаются.
    /// </summary>
    public static bool operator !=(Unit left, Unit right) => false;
}
