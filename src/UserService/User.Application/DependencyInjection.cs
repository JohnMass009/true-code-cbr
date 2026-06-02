using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using User.Application.Behaviors;
using User.Application.Common;

namespace User.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddUserApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Register every concrete IRequestHandler<,> by its closed interface, so
        // endpoints can inject the exact handler they need (compile-time wiring).
        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(c => c
                .AssignableTo(typeof(IRequestHandler<,>))
                .Where(t => !t.IsGenericTypeDefinition)) // exclude the open-generic decorator
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.AddValidatorsFromAssembly(assembly);

        // Layer validation over each handler via open-generic decoration — this
        // replaces the MediatR IPipelineBehavior. No LoggingBehavior (Serilog covers it).
        services.Decorate(typeof(IRequestHandler<,>), typeof(ValidationDecorator<,>));

        return services;
    }
}
