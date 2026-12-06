using Marmite.Application.Users.ActivateUser;
using Marmite.Application.Users.CreateUser;
using Marmite.Application.Users.DeactivateUser;
using Marmite.Application.Users.SuspendUser;
using Marmite.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers.Users;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly CreateUserHandler _createHandler;
    private readonly ActivateUserHandler _activateHandler;
    private readonly SuspendUserHandler _suspendHandler;
    private readonly DeactivateUserHandler _deactivateHandler;

    public UsersController(
        CreateUserHandler createHandler,
        ActivateUserHandler activateHandler,
        SuspendUserHandler suspendHandler,
        DeactivateUserHandler deactivateHandler)
    {
        _createHandler = createHandler;
        _activateHandler = activateHandler;
        _suspendHandler = suspendHandler;
        _deactivateHandler = deactivateHandler;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken)
    {
        var command = new CreateUserCommand(UserId.New());

        var result = await _createHandler.Handle(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "User.AlreadyExists" =>
                    Conflict(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                "User.InvalidId" =>
                    BadRequest(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                _ =>
                    StatusCode(
                        StatusCodes.Status500InternalServerError,
                        new
                        {
                            Code = result.Error.Code,
                            Message = result.Error.Description
                        })
            };
        }

        return Ok(new
        {
            Success = true,
            UserId = result.Value.Id.Value,
            Status = result.Value.Status
        });
    }

    [HttpPost("{userId:guid}/activate")]
    public Task<IActionResult> Activate(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return ExecuteTransition(
            new ActivateUserCommand(new UserId(userId)),
            _activateHandler.Handle,
            cancellationToken);
    }

    [HttpPost("{userId:guid}/suspend")]
    public Task<IActionResult> Suspend(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return ExecuteTransition(
            new SuspendUserCommand(new UserId(userId)),
            _suspendHandler.Handle,
            cancellationToken);
    }

    [HttpPost("{userId:guid}/deactivate")]
    public Task<IActionResult> Deactivate(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return ExecuteTransition(
            new DeactivateUserCommand(new UserId(userId)),
            _deactivateHandler.Handle,
            cancellationToken);
    }

    private async Task<IActionResult> ExecuteTransition<TCommand>(
        TCommand command,
        Func<TCommand, CancellationToken, Task<Marmite.SharedKernel.Primitives.Result>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler(
            command,
            cancellationToken);

        if (result.IsSuccess)
        {
            return Ok(new
            {
                Success = true
            });
        }

        return result.Error.Code switch
        {
            "User.NotFound" =>
                NotFound(new
                {
                    Code = result.Error.Code,
                    Message = result.Error.Description
                }),

            "User.InvalidStatusTransition" =>
                BadRequest(new
                {
                    Code = result.Error.Code,
                    Message = result.Error.Description
                }),

            _ =>
                StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    })
        };
    }
}
