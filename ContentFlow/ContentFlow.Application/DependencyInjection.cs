using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using ContentFlow.Application.Common.Behaviors;
using FluentValidation;
using LazyAlexator;

namespace ContentFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddLazyAlexator(Assembly.GetExecutingAssembly());
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));

        return services;
    }
}