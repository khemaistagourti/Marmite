using Marmite.Application.Abstractions;
using Marmite.Application.Orders;
using Marmite.Application.Orders.CreateOrder;
using Marmite.Domain.Orders;
using Marmite.SharedKernel.Primitives;
using Marmite.UnitTests.Support;

namespace Marmite.UnitTests.Orders;

/// <summary>Prestataire en ligne simulé : enregistre les appels, ne contacte personne.</summary>
public sealed class FakeHostedGateway : IPaymentGateway, IHostedCheckoutGateway
{
    public bool UsesHostedCheckout => true;

    public bool FailRefunds { get; set; }

    public List<(string Success, string Cancel)> Sessions { get; } = [];

    public List<string> RefundedReferences { get; } = [];

    public Task<PaymentOutcome> ChargeAsync(Order order, PaymentMethod method, CancellationToken cancellationToken)
        => Task.FromResult(PaymentOutcome.Failure("checkout only"));

    public Task<Result<CheckoutSession>> CreateCheckoutAsync(
        Order order, string successUrl, string cancelUrl, CancellationToken cancellationToken)
    {
        Sessions.Add((successUrl, cancelUrl));

        return Task.FromResult(
            Result<CheckoutSession>.Success(new CheckoutSession("cs_test_1", "https://pay.test/cs_test_1")));
    }

    public Task<PaymentOutcome> RefundAsync(Order order, CancellationToken cancellationToken)
        => RefundReferenceAsync(order.PaymentReference ?? "none", "k", cancellationToken);

    public Task<PaymentOutcome> RefundReferenceAsync(
        string paymentReference, string idempotencyKey, CancellationToken cancellationToken)
    {
        if (FailRefunds)
        {
            return Task.FromResult(PaymentOutcome.Failure("refused"));
        }

        RefundedReferences.Add(paymentReference);

        return Task.FromResult(PaymentOutcome.Success("re_test_1"));
    }
}

/// <summary>
/// BR-500, BR-522, BR-541 : paiement en ligne. Le client ne peut jamais se déclarer « payé » :
/// seule la confirmation du prestataire valide, une seule fois, et un paiement inutilisable
/// est remboursé.
/// </summary>
public sealed class HostedPaymentTests
{
    private const string Reference = "pi_test_123";

    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly TestWorld _w = new();
    private readonly FakeHostedGateway _gateway = new();
    private readonly CheckoutOptions _options = new("https://marmite.test/");

    private CreateOrderHandler Create => new(_w.Orders, _w.Offers, _w.Cooks, _w.Time);
    private PayOrderHandler Pay => new(_w.Orders, _gateway, _w.Time);
    private StartCheckoutHandler Start => new(_w.Orders, _gateway, _options);
    private ConfirmHostedPaymentHandler Confirm => new(_w.Orders, _gateway, _w.Time);
    private CancelOrderHandler Cancel => new(_w.Orders, _w.Offers, _gateway, _w.Time);

    private async Task<OrderId> Place()
    {
        var offer = _w.AddOffer(quantity: 10, price: 5m);
        var result = await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 2), Ct);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : "");

        return result.Value;
    }

    private Order Get(OrderId id) => _w.Store.Orders[id];

    [Fact]
    public async Task Start_checkout_returns_the_provider_page_with_return_urls_for_this_order()
    {
        var id = await Place();

        var result = await Start.Handle(new StartCheckoutCommand(_w.Customer, id, PaymentMethod.Card), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal("https://pay.test/cs_test_1", result.Value.Url);
        var session = Assert.Single(_gateway.Sessions);
        Assert.Equal($"https://marmite.test/orders/{id.Value}?payment=success", session.Success);
        Assert.Equal($"https://marmite.test/orders/{id.Value}?payment=cancelled", session.Cancel);
        Assert.Equal(PaymentStatus.Initiated, Get(id).PaymentStatus);
    }

    [Fact]
    public async Task Start_checkout_refuses_another_customer_and_a_cook()
    {
        var id = await Place();

        var other = await Start.Handle(new StartCheckoutCommand(_w.OtherCustomer, id, PaymentMethod.Card), Ct);
        var cook = await Start.Handle(new StartCheckoutCommand(_w.Cook, id, PaymentMethod.Card), Ct);

        Assert.Equal("Order.NotFound", other.Error.Code);
        Assert.Equal("Auth.Forbidden", cook.Error.Code);
        Assert.Empty(_gateway.Sessions);
    }

    [Fact]
    public async Task Start_checkout_only_accepts_card_online()
    {
        var id = await Place();

        var result = await Start.Handle(new StartCheckoutCommand(_w.Customer, id, PaymentMethod.MealVoucher), Ct);

        Assert.Equal("Payment.MethodNotSupported", result.Error.Code);
    }

    [Fact]
    public async Task Start_checkout_refuses_a_cancelled_or_already_paid_order()
    {
        var cancelled = await Place();
        Assert.True((await Cancel.Handle(new CancelOrderCommand(_w.Customer, cancelled), Ct)).IsSuccess);

        var paid = await Place();
        Assert.True((await Confirm.Handle(new ConfirmHostedPaymentCommand(paid, Reference), Ct)).IsSuccess);

        var c = await Start.Handle(new StartCheckoutCommand(_w.Customer, cancelled, PaymentMethod.Card), Ct);
        var p = await Start.Handle(new StartCheckoutCommand(_w.Customer, paid, PaymentMethod.Card), Ct);

        Assert.Equal("Order.InvalidStatus", c.Error.Code);
        Assert.Equal("Order.InvalidPaymentStatus", p.Error.Code);
    }

    [Fact]
    public async Task Start_checkout_is_unavailable_with_the_simulated_gateway()
    {
        var id = await Place();
        var handler = new StartCheckoutHandler(_w.Orders, _w.Payments, _options);

        var result = await handler.Handle(new StartCheckoutCommand(_w.Customer, id, PaymentMethod.Card), Ct);

        Assert.Equal("Payment.CheckoutUnavailable", result.Error.Code);
    }

    [Fact]
    public async Task Direct_pay_cannot_mark_an_order_paid_when_checkout_is_required()
    {
        var id = await Place();

        var result = await Pay.Handle(new PayOrderCommand(_w.Customer, id, PaymentMethod.Card), Ct);

        Assert.Equal("Payment.UseCheckout", result.Error.Code);
        Assert.Equal(PaymentStatus.Initiated, Get(id).PaymentStatus);
    }

    [Fact]
    public async Task Provider_confirmation_validates_the_payment_and_keeps_the_reference()
    {
        var id = await Place();

        var result = await Confirm.Handle(new ConfirmHostedPaymentCommand(id, Reference), Ct);

        Assert.Equal(HostedPaymentOutcome.Validated, result.Value);
        var order = Get(id);
        Assert.Equal(PaymentStatus.Validated, order.PaymentStatus);
        Assert.Equal(PaymentMethod.Card, order.PaymentMethod);
        Assert.Equal(Reference, order.PaymentReference);
        Assert.NotNull(order.PaidAt);
        Assert.Contains(order.Events, e => e.Type == OrderEventTypes.PaymentValidated);
    }

    [Fact]
    public async Task Provider_confirmation_is_idempotent()
    {
        var id = await Place();

        await Confirm.Handle(new ConfirmHostedPaymentCommand(id, Reference), Ct);
        var again = await Confirm.Handle(new ConfirmHostedPaymentCommand(id, Reference), Ct);

        Assert.Equal(HostedPaymentOutcome.AlreadyHandled, again.Value);
        Assert.Single(Get(id).Events, e => e.Type == OrderEventTypes.PaymentValidated);
        Assert.Empty(_gateway.RefundedReferences);
    }

    [Fact]
    public async Task Payment_for_a_cancelled_order_is_refunded_and_flagged()
    {
        var id = await Place();
        Assert.True((await Cancel.Handle(new CancelOrderCommand(_w.Customer, id), Ct)).IsSuccess);

        var result = await Confirm.Handle(new ConfirmHostedPaymentCommand(id, Reference), Ct);

        Assert.Equal(HostedPaymentOutcome.Refunded, result.Value);
        Assert.Equal(Reference, Assert.Single(_gateway.RefundedReferences));
        var order = Get(id);
        Assert.Equal(PaymentStatus.RequiresIntervention, order.PaymentStatus);
        Assert.Contains(order.Events, e => e.Type == OrderEventTypes.PaymentRequiresIntervention);
        Assert.Contains(order.Events, e => e.Type == OrderEventTypes.PaymentRefunded);
    }

    [Fact]
    public async Task Payment_for_an_unknown_order_is_refunded()
    {
        var result = await Confirm.Handle(new ConfirmHostedPaymentCommand(OrderId.New(), Reference), Ct);

        Assert.Equal(HostedPaymentOutcome.Refunded, result.Value);
        Assert.Equal(Reference, Assert.Single(_gateway.RefundedReferences));
    }

    [Fact]
    public async Task A_failed_refund_is_reported_so_the_provider_retries()
    {
        _gateway.FailRefunds = true;

        var result = await Confirm.Handle(new ConfirmHostedPaymentCommand(OrderId.New(), Reference), Ct);

        Assert.True(result.IsFailure);
        Assert.Equal("Payment.RefundFailed", result.Error.Code);
    }

    [Fact]
    public async Task Cancelling_a_paid_order_refunds_through_the_provider_with_its_reference()
    {
        var id = await Place();
        await Confirm.Handle(new ConfirmHostedPaymentCommand(id, Reference), Ct);

        var result = await Cancel.Handle(new CancelOrderCommand(_w.Customer, id), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(Reference, Assert.Single(_gateway.RefundedReferences));
        Assert.Equal(PaymentStatus.Refunded, Get(id).PaymentStatus);
    }

    [Fact]
    public async Task Simulated_payment_also_records_a_reference()
    {
        var offer = _w.AddOffer(quantity: 10, price: 5m);
        var created = await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 1), Ct);
        var simulated = new PayOrderHandler(_w.Orders, _w.Payments, _w.Time);

        var result = await simulated.Handle(new PayOrderCommand(_w.Customer, created.Value, PaymentMethod.Card), Ct);

        Assert.True(result.IsSuccess);
        Assert.Contains("sim-pay-", Get(created.Value).PaymentReference);
    }
}
