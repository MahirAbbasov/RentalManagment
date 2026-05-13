namespace RentalManagement.Application.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenService
{
    string Create(Guid userId, string username, string role);
}

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Username { get; }
    string? Role { get; }
    Guid? CompanyId { get; }     // x-company-id header
    string Ip { get; }
}
