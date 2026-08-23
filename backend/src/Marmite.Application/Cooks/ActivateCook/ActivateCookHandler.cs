using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Cooks.ActivateCook;

public sealed class ActivateCookHandler
{
    private readonly ICookRepository _repository;

    public ActivateCookHandler(ICookRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(
        ActivateCookCommand command,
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

        var result = cook.Activate();

        if (result.IsFailure)
        {
            return result;
        }

        await _repository.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
