using System.Text.Json;
using Marmite.Application.Abstractions;
using Marmite.Application.Orders;
using Marmite.Contracts.Orders;
using Marmite.Domain.Orders;
using Marmite.Infrastructure.Common.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marmite.Api.Controllers;

/// <summary>
/// Paiement en ligne : mode actif (pour le front) et confirmation du prestataire (webhook).
/// </summary>
[Route("api/payments")]
public sealed class PaymentsController : MarmiteControllerBase
{
    /// <summary>Indique au front s'il doit rediriger vers la page de paiement sécurisée.</summary>
    [HttpGet("config")]
    [AllowAnonymous]
    public IActionResult Config([FromServices] IPaymentGateway gateway)
    {
        return Ok(new PaymentConfigDto(gateway.UsesHostedCheckout ? "Stripe" : "Fake"));
    }

    /// <summary>
    /// Webhook Stripe. Ouvert (Stripe n'a pas de compte Marmite) mais protégé par la signature
    /// HMAC : une requête non signée est refusée avant tout effet (BR-620, BR-622).
    /// </summary>
    [HttpPost("stripe/webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> StripeWebhook(
        [FromServices] StripeWebhookVerifier? verifier,
        [FromServices] ConfirmHostedPaymentHandler handler,
        [FromServices] TimeProvider time,
        [FromServices] ILogger<PaymentsController> logger,
        CancellationToken cancellationToken)
    {
        if (verifier is null)
        {
            return NotFound();
        }

        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);

        if (!verifier.IsValid(
                payload,
                Request.Headers["Stripe-Signature"].ToString(),
                time.GetUtcNow()))
        {
            logger.LogWarning("Stripe webhook rejected: invalid signature.");
            return BadRequest(new { code = "Payment.InvalidSignature", message = "Invalid signature." });
        }

        JsonDocument json;

        try
        {
            json = JsonDocument.Parse(payload);
        }
        catch (JsonException)
        {
            return BadRequest(new { code = "Payment.InvalidPayload", message = "Invalid payload." });
        }

        using (json)
        {
            var root = json.RootElement;
            var type = root.TryGetProperty("type", out var typeElement) ? typeElement.GetString() : null;

            // Seuls les paiements aboutis nous concernent ; les autres événements sont acquittés.
            if (type is not ("checkout.session.completed" or "checkout.session.async_payment_succeeded"))
            {
                return Ok();
            }

            var session = root.GetProperty("data").GetProperty("object");

            var paid = session.TryGetProperty("payment_status", out var status) &&
                       status.GetString() == "paid";

            var reference = session.TryGetProperty("payment_intent", out var intent)
                ? intent.GetString()
                : null;

            var orderRef = session.TryGetProperty("client_reference_id", out var client)
                ? client.GetString()
                : null;

            if (!paid || string.IsNullOrEmpty(reference) || !Guid.TryParse(orderRef, out var orderGuid))
            {
                return Ok();
            }

            var result = await handler.Handle(
                new ConfirmHostedPaymentCommand(new OrderId(orderGuid), reference),
                cancellationToken);

            if (result.IsFailure)
            {
                // Réponse en erreur : Stripe renvoie l'événement plus tard (nouvel essai).
                logger.LogError(
                    "Stripe payment {Reference} for order {OrderId} could not be applied: {Code}",
                    reference,
                    orderGuid,
                    result.Error.Code);

                return StatusCode(StatusCodes.Status500InternalServerError);
            }

            logger.LogInformation(
                "Stripe payment {Reference} for order {OrderId}: {Outcome}",
                reference,
                orderGuid,
                result.Value);

            return Ok();
        }
    }
}
