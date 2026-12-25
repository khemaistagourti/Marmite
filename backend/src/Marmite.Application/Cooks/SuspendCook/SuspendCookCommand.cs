using Marmite.Domain.Cooks;

namespace Marmite.Application.Cooks.SuspendCook;

public sealed record SuspendCookCommand(CookId CookId);
