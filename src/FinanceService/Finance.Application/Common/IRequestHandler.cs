namespace Finance.Application.Common;

// Replaces MediatR's IRequestHandler. A request is handled by exactly one handler,
// which is injected directly into the endpoint — no runtime dispatch, no marker
// interface, F12 navigates straight to the implementation. Cross-cutting validation
// is layered on top via ValidationDecorator (registered with Scrutor.Decorate).
public interface IRequestHandler<in TRequest, TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
