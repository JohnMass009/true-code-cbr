namespace User.Application.Abstractions;

public interface ITokenIssuer
{
    string Issue(Guid userId, string userName);
}
