using Marmite.Domain.Cooks;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Application.Cooks.CreateCook;

public sealed class CreateCookHandler
{
    private readonly ICookRepository _repository;

    public CreateCookHandler(ICookRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Cook>> Handle(
        CreateCookCommand command,
        CancellationToken cancellationToken)
    {
        var existing = await _repository.GetByIdAsync(
            command.CookId,
            cancellationToken);

        if (existing is not null)
        {
            return Result<Cook>.Failure(
                new Error(
                    "Cook.AlreadyExists",
                    "A cook with this id already exists."));
        }

        Cook cook;

        try
        {
            cook = Cook.Create(command.CookId);
        }
        catch (ArgumentException exception)
        {
            return Result<Cook>.Failure(
                new Error(
                    "Cook.InvalidId",
                    exception.Message));
        }

        await _repository.AddAsync(
            cook,
            cancellationToken);

        await _repository.SaveChangesAsync(
            cancellationToken);

        return Result<Cook>.Success(cook);
    }
}
