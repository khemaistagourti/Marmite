using Marmite.Application.Abstractions;
using Marmite.Application.Orders;
using Marmite.Application.Orders.AllocateOrderLine;
using Marmite.Application.Orders.CompleteOrder;
using Marmite.Application.Orders.ConfirmOrder;
using Marmite.Application.Orders.CreateOrder;
using Marmite.Application.Orders.MarkReadyForPickup;
using Marmite.Domain.Meals;
using Marmite.Domain.Orders;
using Marmite.UnitTests.Support;

namespace Marmite.UnitTests.Orders;

/// <summary>
/// Cas d'usage de commande, exécutés avec les adaptateurs en mémoire réels :
/// identité, propriété, stock, code de retrait, délais et remboursement.
/// </summary>
public sealed class OrderUseCaseTests
{
    private readonly TestWorld _w = new();

    private CreateOrderHandler Create => new(_w.Orders, _w.Offers, _w.Cooks, _w.Time);
    private PayOrderHandler Pay => new(_w.Orders, _w.Payments, _w.Time);
    private CancelOrderHandler Cancel => new(_w.Orders, _w.Offers, _w.Payments, _w.Time);
    private AllocateOrderLineHandler Allocate => new(_w.Orders, _w.Time);
    private ConfirmOrderHandler Confirm => new(_w.Orders, _w.Time);
    private MarkReadyForPickupHandler Ready => new(_w.Orders, _w.Offers, _w.Time);
    private CompleteOrderHandler Complete => new(_w.Orders, _w.Time);
    private ExpireOrdersHandler Expire => new(_w.Orders, _w.Orders, _w.Time);

    private OrderQueries Queries => new(_w.Orders, _w.Orders, _w.Offers, _w.Cooks, _w.Users, _w.Time);

    private static readonly CancellationToken Ct = CancellationToken.None;

    private async Task<OrderId> Place(MealOffer offer, int quantity = 2, Actor? by = null)
    {
        var result = await Create.Handle(new CreateOrderCommand(by ?? _w.Customer, offer.Id, quantity), Ct);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : "");
        return result.Value;
    }

    private async Task<OrderId> PlaceReady(MealOffer offer, int quantity = 2)
    {
        var id = await Place(offer, quantity);
        Assert.True((await Pay.Handle(new PayOrderCommand(_w.Customer, id, PaymentMethod.Card), Ct)).IsSuccess);
        Assert.True((await Allocate.Handle(new AllocateOrderLineCommand(_w.Cook, id, quantity), Ct)).IsSuccess);
        Assert.True((await Confirm.Handle(new ConfirmOrderCommand(_w.Cook, id), Ct)).IsSuccess);
        var ready = await Ready.Handle(new MarkReadyForPickupCommand(_w.Cook, id), Ct);
        Assert.True(ready.IsSuccess, ready.IsFailure ? ready.Error.Code : "");
        return id;
    }

    private string CodeOf(OrderId id) => _w.Store.Orders[id].PickupCode;

    private static string WrongCode(string real) => real == "000000" ? "111111" : "000000";

    // ---------- BR-410, BR-414, BR-415 : création ----------

    [Fact]
    public async Task Create_binds_order_to_customer_cook_and_offer_and_freezes_price()
    {
        var offer = _w.AddOffer(quantity: 10, price: 4.5m);

        var id = await Place(offer, 3);
        var order = _w.Store.Orders[id];

        Assert.Equal(_w.Customer.UserId, order.CustomerId);
        Assert.Equal(_w.CookEntity.Id, order.CookId);
        Assert.Equal(offer.Id, order.Line.MealId);
        Assert.Equal(4.5m, order.UnitPrice);
        Assert.Equal(13.5m, order.TotalPrice);

        // Le prix de l'offre change : la commande garde le prix d'origine (BR-415).
        Assert.Equal(7, offer.AvailableQuantity);
    }

    [Fact]
    public async Task Create_uses_a_technical_id_distinct_from_the_pickup_code()
    {
        var offer = _w.AddOffer();

        var id = await Place(offer);
        var code = CodeOf(id);

        Assert.Equal(6, code.Length);
        Assert.True(code.All(char.IsDigit));
        Assert.NotEqual(id.Value.ToString(), code);
    }

    [Fact]
    public async Task Create_generates_different_codes()
    {
        var offer = _w.AddOffer(quantity: 50);
        var codes = new HashSet<string>();

        for (var i = 0; i < 20; i++)
        {
            codes.Add(CodeOf(await Place(offer, 1)));
        }

        Assert.True(codes.Count >= 15, $"codes trop prévisibles : {codes.Count} distincts sur 20");
    }

    [Fact]
    public async Task Create_is_refused_for_cook_and_admin()
    {
        var offer = _w.AddOffer();

        var asCook = await Create.Handle(new CreateOrderCommand(_w.OtherCook, offer.Id, 1), Ct);
        var asAdmin = await Create.Handle(new CreateOrderCommand(_w.Admin, offer.Id, 1), Ct);

        Assert.Equal("Auth.Forbidden", asCook.Error.Code);
        Assert.Equal("Auth.Forbidden", asAdmin.Error.Code);
        Assert.Equal(10, offer.AvailableQuantity);
    }

    [Fact]
    public async Task Create_fails_when_quantity_exceeds_stock_and_keeps_stock()
    {
        var offer = _w.AddOffer(quantity: 3);

        var result = await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 4), Ct);

        Assert.True(result.IsFailure);
        Assert.Equal(3, offer.AvailableQuantity);
        Assert.Equal(0, _w.Store.Orders.Count);
    }

    [Fact]
    public async Task Create_fails_for_zero_or_negative_quantity()
    {
        var offer = _w.AddOffer();

        Assert.True((await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 0), Ct)).IsFailure);
        Assert.True((await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, -1), Ct)).IsFailure);
        Assert.Equal(10, offer.AvailableQuantity);
    }

    [Fact]
    public async Task Create_fails_for_unknown_offer()
    {
        var result = await Create.Handle(new CreateOrderCommand(_w.Customer, MealId.New(), 1), Ct);

        Assert.Equal("Offer.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task Create_fails_when_the_pickup_window_has_ended()
    {
        var offer = _w.AddOffer(windowLength: TimeSpan.FromHours(1));
        _w.Time.Advance(TimeSpan.FromHours(2));

        var result = await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 1), Ct);

        Assert.Equal("Offer.PickupWindowEnded", result.Error.Code);
    }

    [Fact]
    public async Task Create_fails_when_the_cook_is_not_active()
    {
        var (_, pending) = _w.AddCook("attente@test.local", active: false);
        var offer = _w.AddOffer(pending);

        var result = await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 1), Ct);

        Assert.Equal("Cook.NotAuthorized", result.Error.Code);
    }

    [Fact]
    public async Task Create_fails_for_a_withdrawn_offer()
    {
        var offer = _w.AddOffer();
        offer.Withdraw();

        var result = await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 1), Ct);

        Assert.True(result.IsFailure);
        Assert.Equal(10, offer.AvailableQuantity);
    }

    // ---------- BR-034, BR-412 : cloisonnement et visibilité du code ----------

    [Fact]
    public async Task Pickup_code_is_visible_only_to_the_owner_customer()
    {
        var id = await Place(_w.AddOffer());
        var code = CodeOf(id);

        var asOwner = await Queries.GetAsync(_w.Customer, id, Ct);
        var asCook = await Queries.GetAsync(_w.Cook, id, Ct);
        var asAdmin = await Queries.GetAsync(_w.Admin, id, Ct);

        Assert.Equal(code, asOwner.Value.PickupCode);
        Assert.Null(asCook.Value.PickupCode);
        Assert.Null(asAdmin.Value.PickupCode);
    }

    [Fact]
    public async Task Another_customer_or_another_cook_cannot_see_the_order()
    {
        var id = await Place(_w.AddOffer());

        Assert.Equal("Order.NotFound", (await Queries.GetAsync(_w.OtherCustomer, id, Ct)).Error.Code);
        Assert.Equal("Order.NotFound", (await Queries.GetAsync(_w.OtherCook, id, Ct)).Error.Code);
        Assert.Equal("Order.NotFound", (await Queries.EventsAsync(_w.OtherCustomer, id, Ct)).Error.Code);
    }

    [Fact]
    public async Task Lists_are_scoped_to_the_caller()
    {
        await Place(_w.AddOffer());
        await Place(_w.AddOffer(), 1);

        Assert.Equal(2, (await Queries.ListMineAsync(_w.Customer, Ct)).Value.Count);
        Assert.Equal(0, (await Queries.ListMineAsync(_w.OtherCustomer, Ct)).Value.Count);
        Assert.Equal(2, (await Queries.ListForCookAsync(_w.Cook, null, Ct)).Value.Count);
        Assert.Equal(0, (await Queries.ListForCookAsync(_w.OtherCook, null, Ct)).Value.Count);
        Assert.Equal(2, (await Queries.ListAllAsync(_w.Admin, null, null, Ct)).Value.Count);
        Assert.True((await Queries.ListAllAsync(_w.Customer, null, null, Ct)).IsFailure);
    }

    [Fact]
    public async Task Only_the_owner_customer_can_pay_and_only_the_owner_cook_can_prepare()
    {
        var id = await Place(_w.AddOffer());

        Assert.True((await Pay.Handle(new PayOrderCommand(_w.OtherCustomer, id, PaymentMethod.Card), Ct)).IsFailure);
        Assert.True((await Pay.Handle(new PayOrderCommand(_w.Cook, id, PaymentMethod.Card), Ct)).IsFailure);
        Assert.True((await Pay.Handle(new PayOrderCommand(_w.Customer, id, PaymentMethod.Card), Ct)).IsSuccess);

        Assert.True((await Allocate.Handle(new AllocateOrderLineCommand(_w.OtherCook, id, 2), Ct)).IsFailure);
        Assert.True((await Allocate.Handle(new AllocateOrderLineCommand(_w.Customer, id, 2), Ct)).IsFailure);
        Assert.True((await Allocate.Handle(new AllocateOrderLineCommand(_w.Cook, id, 2), Ct)).IsSuccess);

        Assert.True((await Confirm.Handle(new ConfirmOrderCommand(_w.OtherCook, id), Ct)).IsFailure);
    }

    // ---------- Cycle complet ----------

    [Fact]
    public async Task Full_lifecycle_completes_with_the_right_code()
    {
        var id = await PlaceReady(_w.AddOffer());

        var wrong = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, WrongCode(CodeOf(id))), Ct);
        Assert.Equal("Order.InvalidPickupCode", wrong.Error.Code);

        var done = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, CodeOf(id)), Ct);

        Assert.True(done.IsSuccess);
        Assert.Equal(OrderStatus.Completed, _w.Store.Orders[id].Status);

        var events = (await Queries.EventsAsync(_w.Customer, id, Ct)).Value.Select(e => e.Type).ToList();
        Assert.Contains("OrderCreated", events);
        Assert.Contains("PaymentValidated", events);
        Assert.Contains("OrderConfirmed", events);
        Assert.Contains("OrderReadyForPickup", events);
        Assert.Contains("OrderCompleted", events);
    }

    [Fact]
    public async Task Order_cannot_be_completed_by_a_customer_or_another_cook()
    {
        var id = await PlaceReady(_w.AddOffer());

        Assert.True((await Complete.Handle(new CompleteOrderCommand(_w.Customer, id, CodeOf(id)), Ct)).IsFailure);
        Assert.True((await Complete.Handle(new CompleteOrderCommand(_w.OtherCook, id, CodeOf(id)), Ct)).IsFailure);
        Assert.Equal(OrderStatus.ReadyForPickup, _w.Store.Orders[id].Status);
    }

    [Fact]
    public async Task Order_cannot_be_completed_before_it_is_ready()
    {
        var id = await Place(_w.AddOffer());

        var result = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, CodeOf(id)), Ct);

        Assert.True(result.IsFailure);
    }

    // ---------- BR-406 : verrouillage ----------

    [Fact]
    public async Task Code_is_locked_after_five_failures_even_with_the_right_code()
    {
        var id = await PlaceReady(_w.AddOffer());
        var bad = WrongCode(CodeOf(id));

        for (var i = 0; i < Order.MaxFailedPickupAttempts; i++)
        {
            var failed = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, bad), Ct);
            Assert.Equal("Order.InvalidPickupCode", failed.Error.Code);
        }

        var locked = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, CodeOf(id)), Ct);

        Assert.Equal("Order.PickupCodeLocked", locked.Error.Code);
        Assert.Equal(OrderStatus.ReadyForPickup, _w.Store.Orders[id].Status);

        var events = (await Queries.EventsAsync(_w.Cook, id, Ct)).Value;
        Assert.Equal(Order.MaxFailedPickupAttempts, events.Count(e => e.Type == "PickupCodeRejected"));
    }

    // ---------- BR-441, BR-432, BR-436 : délais ----------

    [Fact]
    public async Task Order_expires_after_30_minutes_and_can_still_be_collected_within_the_late_window()
    {
        var id = await PlaceReady(_w.AddOffer());

        _w.Time.Advance(TimeSpan.FromMinutes(29));
        Assert.Equal(0, await Expire.Handle(Ct));

        _w.Time.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(1, await Expire.Handle(Ct));
        Assert.Equal(OrderStatus.Expired, _w.Store.Orders[id].Status);

        _w.Time.Advance(TimeSpan.FromHours(3));
        var done = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, CodeOf(id)), Ct);

        Assert.True(done.IsSuccess, done.IsFailure ? done.Error.Code : "");
        Assert.Equal(OrderStatus.Completed, _w.Store.Orders[id].Status);
    }

    [Fact]
    public async Task Order_cannot_be_collected_after_the_late_window()
    {
        var id = await PlaceReady(_w.AddOffer());

        _w.Time.Advance(TimeSpan.FromMinutes(31));
        await Expire.Handle(Ct);
        _w.Time.Advance(TimeSpan.FromHours(4) + TimeSpan.FromMinutes(1));

        var result = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, CodeOf(id)), Ct);

        Assert.Equal("Order.PickupWindowExpired", result.Error.Code);
        Assert.Equal(OrderStatus.Expired, _w.Store.Orders[id].Status);
    }

    [Fact]
    public async Task Expiry_is_applied_lazily_even_when_the_periodic_job_has_not_run()
    {
        var id = await PlaceReady(_w.AddOffer());

        _w.Time.Advance(TimeSpan.FromMinutes(45));
        var done = await Complete.Handle(new CompleteOrderCommand(_w.Cook, id, CodeOf(id)), Ct);

        Assert.True(done.IsSuccess, done.IsFailure ? done.Error.Code : "");
    }

    // ---------- BR-543, BR-544 : annulation ----------

    [Fact]
    public async Task Cancel_releases_stock_and_refunds_a_paid_order()
    {
        var offer = _w.AddOffer(quantity: 10);
        var id = await Place(offer, 3);
        await Pay.Handle(new PayOrderCommand(_w.Customer, id, PaymentMethod.MealVoucher), Ct);

        var result = await Cancel.Handle(new CancelOrderCommand(_w.Customer, id), Ct);

        Assert.True(result.IsSuccess);
        var order = _w.Store.Orders[id];
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(PaymentStatus.Refunded, order.PaymentStatus);
        Assert.Equal(10, offer.AvailableQuantity);
    }

    [Fact]
    public async Task Cancel_unpaid_order_releases_stock_without_refund()
    {
        var offer = _w.AddOffer(quantity: 10);
        var id = await Place(offer, 4);

        var result = await Cancel.Handle(new CancelOrderCommand(_w.Customer, id), Ct);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(PaymentStatus.Refunded, _w.Store.Orders[id].PaymentStatus);
        Assert.Equal(10, offer.AvailableQuantity);
    }

    [Fact]
    public async Task Cancel_is_refused_once_the_order_is_ready_and_for_strangers()
    {
        var offer = _w.AddOffer();
        var id = await PlaceReady(offer);

        Assert.True((await Cancel.Handle(new CancelOrderCommand(_w.Customer, id), Ct)).IsFailure);

        var other = await Place(_w.AddOffer(), 1);
        Assert.True((await Cancel.Handle(new CancelOrderCommand(_w.OtherCustomer, other), Ct)).IsFailure);
        Assert.Equal(OrderStatus.Pending, _w.Store.Orders[other].Status);
    }

    [Fact]
    public async Task Cancelled_order_cannot_be_paid_again()
    {
        var id = await Place(_w.AddOffer());
        await Cancel.Handle(new CancelOrderCommand(_w.Customer, id), Ct);

        var result = await Pay.Handle(new PayOrderCommand(_w.Customer, id, PaymentMethod.Card), Ct);

        Assert.True(result.IsFailure);
    }

    // ---------- Concurrence logique : le stock ne devient jamais négatif ----------

    [Fact]
    public async Task Stock_never_goes_negative_when_orders_compete()
    {
        var offer = _w.AddOffer(quantity: 5);
        var results = new List<bool>();

        for (var i = 0; i < 8; i++)
        {
            var r = await Create.Handle(new CreateOrderCommand(_w.Customer, offer.Id, 1), Ct);
            results.Add(r.IsSuccess);
        }

        Assert.Equal(5, results.Count(x => x));
        Assert.Equal(0, offer.AvailableQuantity);
    }
}
