using Marmite.Domain.Cooks;

namespace Marmite.Application.Cooks.DeactivateCook;

public sealed record DeactivateCookCommand(CookId CookId);
