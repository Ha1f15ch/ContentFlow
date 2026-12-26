using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace LazyAlexator;

/// <summary>
/// Методы регистрации LazyAlexator в DI-контейнере.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Регистрирует диспетчер и находит обработчики запросов и событий в указанных сборках.
    /// Поведения конвейера нужно регистрировать отдельно.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="assemblies">Сборки, в которых лежат handlers.</param>
    /// <returns>Та же коллекция сервисов для цепочки вызовов.</returns>
    public static IServiceCollection AddLazyAlexator(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length == 0)
        {
            throw new ArgumentException("Нужно указать хотя бы одну сборку для поиска обработчиков.", nameof(assemblies));
        }

        services.AddTransient<IMediator, Mediator>();

        foreach (var assembly in assemblies)
        {
            RegisterHandlersFromAssembly(services, assembly);
        }

        return services;
    }

    /// <summary>
    /// Регистрирует все классы сборки, которые реализуют обработчики запросов или событий.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="assembly">Сборка с обработчиками.</param>
    private static void RegisterHandlersFromAssembly(IServiceCollection services, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var handlerTypes = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var handlerType in handlerTypes)
        {
            foreach (var serviceType in handlerType.GetInterfaces().Where(IsHandlerInterface))
            {
                services.AddTransient(serviceType, handlerType);
            }
        }
    }

    /// <summary>
    /// Проверяет, что интерфейс — это обработчик запроса или события.
    /// </summary>
    /// <param name="interfaceType">Интерфейс, который реализует класс.</param>
    /// <returns>true, если интерфейс нужно зарегистрировать в DI.</returns>
    private static bool IsHandlerInterface(Type interfaceType)
    {
        if (!interfaceType.IsGenericType)
        {
            return false;
        }

        var genericDefinition = interfaceType.GetGenericTypeDefinition();
        return genericDefinition == typeof(IRequestHandler<,>)
               || genericDefinition == typeof(INotificationHandler<>);
    }
}
