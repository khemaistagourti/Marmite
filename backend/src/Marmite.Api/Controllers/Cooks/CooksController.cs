using Marmite.Application.Cooks.ActivateCook;
using Marmite.Application.Cooks.CreateCook;
using Marmite.Application.Cooks.DeactivateCook;
using Marmite.Application.Cooks.RejectCook;
using Marmite.Application.Cooks.SuspendCook;
using Marmite.Domain.Cooks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers.Cooks;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/cooks")]
public sealed class CooksController : ControllerBase
{
    private readonly CreateCookHandler _createHandler;
    private readonly ActivateCookHandler _activateHandler;
    private readonly SuspendCookHandler _suspendHandler;
    private readonly RejectCookHandler _rejectHandler;
    private readonly DeactivateCookHandler _deactivateHandler;

    public CooksController(
        CreateCookHandler createHandler,
        ActivateCookHandler activateHandler,
        SuspendCookHandler suspendHandler,
        RejectCookHandler rejectHandler,
        DeactivateCookHandler deactivateHandler)
    {
        _createHandler = createHandler;
        _activateHandler = activateHandler;
        _suspendHandler = suspendHandler;
        _rejectHandler = rejectHandler;
        _deactivateHandler = deactivateHandler;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken)
    {
        var command = new CreateCookCommand(CookId.New());

        var result = await _createHandler.Handle(
            command,
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code switch
            {
                "Cook.AlreadyExists" =>
                    Conflict(new
                    {
                        Code = result.Error.Code,
                        Message = result.Error.Description
                    }),

                "Cook.InvalidId" =>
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
            CookId = result.Value.Id.Value,
            Status = result.Value.Status
        });
    }

    [HttpPost("{cookId:guid}/activate")]
    public Task<IActionResult> Activate(
        Guid cookId,
        CancellationToken cancellationToken)
    {
        return ExecuteTransition(
            new ActivateCookCommand(new CookId(cookId)),
            _activateHandler.Handle,
            cancellationToken);
    }

    [HttpPost("{cookId:guid}/suspend")]
    public Task<IActionResult> Suspend(
        Guid cookId,
        CancellationToken cancellationToken)
    {
        return ExecuteTransition(
            new SuspendCookCommand(new CookId(cookId)),
            _suspendHandler.Handle,
            cancellationToken);
    }

    [HttpPost("{cookId:guid}/reject")]
    public Task<IActionResult> Reject(
        Guid cookId,
        CancellationToken cancellationToken)
    {
        return ExecuteTransition(
            new RejectCookCommand(new CookId(cookId)),
            _rejectHandler.Handle,
            cancellationToken);
    }

    [HttpPost("{cookId:guid}/deactivate")]
    public Task<IActionResult> Deactivate(
        Guid cookId,
        CancellationToken cancellationToken)
    {
        return ExecuteTransition(
            new DeactivateCookCommand(new CookId(cookId)),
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
            "Cook.NotFound" =>
                NotFound(new
                {
                    Code = result.Error.Code,
                    Message = result.Error.Description
                }),

            "Cook.InvalidStatusTransition" =>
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
