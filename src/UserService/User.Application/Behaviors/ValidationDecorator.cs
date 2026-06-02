using FluentValidation;
using User.Application.Common;

namespace User.Application.Behaviors;

// Open-generic decorator over IRequestHandler<,>, wired via Scrutor.Decorate.
// Replaces the former MediatR IPipelineBehavior. Only validation — no
// LoggingBehavior, since Serilog request logging already covers
// method/url/status/elapsed (see specs/05).
public sealed class ValidationDecorator<TRequest, TResponse>(
    IRequestHandler<TRequest, TResponse> inner,
    IEnumerable<IValidator<TRequest>> validators)
    : IRequestHandler<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken)
    {
        if (validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var results = await Task.WhenAll(
                validators.Select(v => v.ValidateAsync(context, cancellationToken)));
            var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();
            if (failures.Count != 0)
                throw new ValidationException(failures);
        }

        return await inner.Handle(request, cancellationToken);
    }
}
