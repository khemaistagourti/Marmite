using Marmite.Domain.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Cooks.RejectCook;

public sealed class RejectCookHandler
{
    private readonly ICookRepository _repository;

    public RejectCookHandler(ICookRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(
        RejectCookCommand command,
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

        var result = cook.Reject();

        if (result.IsFailure)
        {
            return result;
        }

        await _repository.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}
