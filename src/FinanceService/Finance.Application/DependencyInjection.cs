using System.Reflection;
using FluentValidation;
using Finance.Application.Behaviors;
using Finance.Application.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Finance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(c => c
                .AssignableTo(typeof(IRequestHandler<,>))
                .Where(t => !t.IsGenericTypeDefinition)) // exclude the open-generic decorator
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.AddValidatorsFromAssembly(assembly);

        services.Decorate(typeof(IRequestHandler<,>), typeof(ValidationDecorator<,>));

        return services;
    }
}
