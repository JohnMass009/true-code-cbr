using User.Application.Common;

namespace User.Application.Commands.Logout;

public sealed class LogoutHandler : IRequestHandler<LogoutCommand, Result>
{
    public Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
        => Task.FromResult(Result.Success());
}
