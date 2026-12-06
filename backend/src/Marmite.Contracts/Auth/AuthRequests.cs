using Marmite.Domain.Cooks;
using Marmite.Domain.Users;

namespace Marmite.Contracts.Auth;

public sealed record CookProfileRequest(
    string BusinessName,
    ActivityType ActivityType,
    string Address,
    double Latitude,
    double Longitude,
    string? RegistrationNumber);

public sealed record RegisterRequest(
    string Email,
    string Password,
    string DisplayName,
    Role Role,
    CookProfileRequest? Cook);

public sealed record LoginRequest(
    string Email,
    string Password);
