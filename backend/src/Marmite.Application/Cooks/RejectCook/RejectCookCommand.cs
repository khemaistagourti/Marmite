using Marmite.Domain.Cooks;

namespace Marmite.Application.Cooks.RejectCook;

public sealed record RejectCookCommand(CookId CookId);
