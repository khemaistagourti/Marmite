using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Marmite.Application.Abstractions;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;
using Microsoft.Extensions.Logging;

namespace Marmite.Infrastructure.Common.Payments;

/// <summary>
/// Paiement par carte via Stripe Checkout (page hébergée par Stripe : Marmite ne voit jamais
/// les données de carte). Appels directs à l'API REST de Stripe, sans bibliothèque tierce.
/// Le paiement est validé par webhook, jamais par le navigateur (BR-522).
/// </summary>
public sealed class StripePaymentGateway : IPaymentGateway, IHostedCheckoutGateway
{
    private readonly HttpClient _http;
    private readonly StripeOptions _options;
    private readonly ILogger<StripePaymentGateway> _logger;

    public StripePaymentGateway(
        HttpClient http,
        StripeOptions options,
        ILogger<StripePaymentGateway> logger)
    {
        _http = http;
        _options = options;
        _logger = logger;

        _http.BaseAddress ??= new Uri("https://api.stripe.com/");
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", options.SecretKey);
    }

    public bool UsesHostedCheckout => true;

    /// <summary>Jamais utilisé : le paiement passe par <see cref="CreateCheckoutAsync"/>.</summary>
    public Task<PaymentOutcome> ChargeAsync(
        Order order,
        PaymentMethod method,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(
            PaymentOutcome.Failure("Online payment goes through the secure checkout page."));
    }

    public async Task<Result<CheckoutSession>> CreateCheckoutAsync(
        Order order,
        string successUrl,
        string cancelUrl,
        CancellationToken cancellationToken)
    {
        var amount = (long)Math.Round(order.TotalPrice * 100m, MidpointRounding.AwayFromZero);

        if (amount <= 0)
        {
            return Result<CheckoutSession>.Failure(
                new Error("Payment.InvalidAmount", "The order amount must be positive."));
        }

        var orderId = order.Id.Value.ToString();

        var form = new List<KeyValuePair<string, string>>
        {
            new("mode", "payment"),
            new("success_url", successUrl),
            new("cancel_url", cancelUrl),
            new("client_reference_id", orderId),
            new("metadata[order_id]", orderId),
            new("payment_intent_data[metadata][order_id]", orderId),
            new("line_items[0][quantity]", "1"),
            new("line_items[0][price_data][currency]", _options.Currency),
            new("line_items[0][price_data][unit_amount]", amount.ToString(CultureInfo.InvariantCulture)),
            new("line_items[0][price_data][product_data][name]", $"Marmite — commande {orderId[..8]}"),
        };

        using var response = await _http.PostAsync(
            "v1/checkout/sessions",
            new FormUrlEncodedContent(form),
            cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Stripe checkout creation failed for order {OrderId}: HTTP {Status} {Body}",
                orderId,
                (int)response.StatusCode,
                Truncate(body));

            return Result<CheckoutSession>.Failure(
                new Error("Payment.ProviderError", "The payment service is unavailable. Please try again."));
        }

        using var json = JsonDocument.Parse(body);
        var id = json.RootElement.GetProperty("id").GetString();
        var url = json.RootElement.GetProperty("url").GetString();

        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(url))
        {
            return Result<CheckoutSession>.Failure(
                new Error("Payment.ProviderError", "The payment service is unavailable. Please try again."));
        }

        return Result<CheckoutSession>.Success(new CheckoutSession(id, url));
    }

    public Task<PaymentOutcome> RefundAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(order.PaymentReference))
        {
            return Task.FromResult(
                PaymentOutcome.Failure("No payment reference is recorded for this order."));
        }

        return RefundReferenceAsync(
            order.PaymentReference,
            $"refund-{order.Id.Value}",
            cancellationToken);
    }

    public async Task<PaymentOutcome> RefundReferenceAsync(
        string paymentReference,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/refunds")
        {
            Content = new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("payment_intent", paymentReference),
            ]),
        };

        request.Headers.Add("Idempotency-Key", idempotencyKey);

        using var response = await _http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Stripe refund failed for {Reference}: HTTP {Status} {Body}",
                paymentReference,
                (int)response.StatusCode,
                Truncate(body));

            return PaymentOutcome.Failure("The refund could not be completed. Please try again.");
        }

        using var json = JsonDocument.Parse(body);
        var id = json.RootElement.GetProperty("id").GetString();

        return PaymentOutcome.Success(id ?? $"refund-{paymentReference}");
    }

    private static string Truncate(string value)
        => value.Length <= 500 ? value : value[..500];
}
