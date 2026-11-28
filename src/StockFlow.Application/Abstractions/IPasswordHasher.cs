using StockFlow.Domain.Users;

namespace StockFlow.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(User user, string password);

    bool Verify(User user, string password);
}
