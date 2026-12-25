using Marmite.Domain.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Cooks.DeactivateCook;

public sealed class DeactivateCookHandler
{
    private readonly ICookRepository _repository;

    public DeactivateCookHandler(ICookRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(
        DeactivateCookCommand command,
        CancellationToken cancellationToken)
    {
        var cook = await _repository.GetByIdAsync(
            command.CookId,
            cancellationToken);

        if (cook is null)
        {
            return Result.Failure(
                new Error(
                    "Cook.NotFound",
                    "Cook was not found."));
        }

        var result = cook.Deactivate();

        if (result.IsFailure)
        {
            return result;
        }

        await _repository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
