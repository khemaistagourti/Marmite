using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Marmite.Domain.Cooks;
using Marmite.Domain.Users;
using Marmite.SharedKernel.Primitives;

namespace Marmite.Domain.Orders;

public sealed class Order
{
    /// <summary>BR-430 : fenêtre normale de retrait.</summary>
    public static readonly TimeSpan NormalPickupWindow =
        TimeSpan.FromMinutes(30);

    /// <summary>BR-432 : fenêtre exceptionnelle après expiration.</summary>
    public static readonly TimeSpan LatePickupWindow =
        TimeSpan.FromHours(4);

    /// <summary>BR-406 : nombre maximal de codes de remise invalides.</summary>
    public const int MaxFailedPickupAttempts = 5;

    private readonly List<OrderEvent> _events = [];

    private Order()
    {
        Line = null!;
        PickupCode = null!;
    }

    private Order(
        OrderId id,
        OrderLine line,
        UserId customerId,
        CookId cookId,
        decimal unitPrice,
        DateTimeOffset createdAt)
    {
        Id = id;
        Line = line;
        CustomerId = customerId;
        CookId = cookId;
        UnitPrice = unitPrice;
        CreatedAt = createdAt;
        Status = OrderStatus.Pending;
        PickupCode = GeneratePickupCode();
        PaymentStatus = PaymentStatus.Initiated;
    }

    /// <summary>Identifiant technique, distinct du code de remise (BR-411).</summary>
    public OrderId Id { get; }

    /// <summary>Client propriétaire de la commande (BR-410).</summary>
    public UserId CustomerId { get; }

    /// <summary>Vendeur concerné (BR-410).</summary>
    public CookId CookId { get; }

    /// <summary>Prix unitaire figé à la création (BR-415).</summary>
    public decimal UnitPrice { get; }

    public decimal TotalPrice => UnitPrice * Line.Quantity;

    public DateTimeOffset CreatedAt { get; }

    public OrderLine Line { get; private set; }

    public string PickupCode { get; }

    public OrderStatus Status { get; private set; }

    public PaymentStatus PaymentStatus { get; private set; }

    public PaymentMethod? PaymentMethod { get; private set; }

    /// <summary>
    /// Référence du paiement chez le prestataire (nécessaire pour le rembourser, BR-541).
    /// </summary>
    public string? PaymentReference { get; private set; }

    public DateTimeOffset? PaidAt { get; private set; }

    public DateTimeOffset? ReadyForPickupAt { get; private set; }

    public DateTimeOffset? ExpiredAt { get; private set; }

    public DateTimeOffset? RefundedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>Nombre de codes de remise invalides déjà saisis (BR-406).</summary>
    public int FailedPickupAttempts { get; private set; }

    /// <summary>Journal des événements (BR-600, BR-602).</summary>
    public IReadOnlyList<OrderEvent> Events => _events;

    /// <summary>Fin de la fenêtre normale de retrait (BR-430).</summary>
    public DateTimeOffset? NormalWindowEndsAt =>
        ReadyForPickupAt?.Add(NormalPickupWindow);

    /// <summary>Fin de la fenêtre de retrait tardif (BR-432).</summary>
    public DateTimeOffset? LateWindowEndsAt =>
        ExpiredAt?.Add(LatePickupWindow);

    /// <summary>
    /// Crée une commande sans rattachement. Réservé aux tests du cycle de vie ;
    /// le code applicatif utilise la surcharge complète (BR-410).
    /// </summary>
    public static Order Create(OrderLine line)
    {
        ArgumentNullException.ThrowIfNull(line);

        return new Order(
            OrderId.New(),
            line,
            UserId.Empty,
            CookId.Empty,
            0m,
            DateTimeOffset.UtcNow);
    }

    public static Order Create(
        OrderLine line,
        UserId customerId,
        CookId cookId,
        decimal unitPrice,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (customerId.IsEmpty)
        {
            throw new ArgumentException(
                "Customer id cannot be empty.",
                nameof(customerId));
        }

        if (cookId.IsEmpty)
        {
            throw new ArgumentException(
                "Cook id cannot be empty.",
                nameof(cookId));
        }

        if (unitPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(unitPrice),
                "Unit price must be greater than zero.");
        }

        return new Order(
            OrderId.New(),
            line,
            customerId,
            cookId,
            unitPrice,
            createdAt);
    }

    /// <summary>BR-413 : source aléatoire cryptographique.</summary>
    private static string GeneratePickupCode()
    {
        return RandomNumberGenerator
            .GetInt32(100000, 1000000)
            .ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Ajoute un événement au journal (BR-602).</summary>
    public void AddEvent(string type, DateTimeOffset at, string actor)
    {
        _events.Add(new OrderEvent(type, at, actor));
    }

    /// <summary>
    /// Alloue une quantité (BR-304..306). L'allocation n'est possible qu'en
    /// <see cref="OrderStatus.Pending"/> (BR-623).
    /// </summary>
    public Result Allocate(int quantity)
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Quantity can only be allocated while the order is pending."));
        }

        return Line.Allocate(quantity);
    }

    public Result Confirm()
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order cannot be confirmed in its current status."));
        }

        if (Line.AllocatedQuantity < Line.Quantity)
        {
            return Result.Failure(
                new Error(
                    "Order.LineNotFullyAllocated",
                    "Order cannot be confirmed because the order line is not fully allocated."));
        }

        Status = OrderStatus.Confirmed;

        return Result.Success();
    }

    public Result MarkReadyForPickup(DateTimeOffset readyAt)
    {
        if (Status != OrderStatus.Confirmed)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can only be marked ready for pickup when it is confirmed."));
        }

        Status = OrderStatus.ReadyForPickup;
        ReadyForPickupAt = readyAt;

        return Result.Success();
    }

    /// <summary>
    /// BR-431 : passe la commande à <see cref="OrderStatus.Expired"/> lorsque la
    /// fenêtre normale est écoulée. BR-441 : la date d'expiration enregistrée est
    /// l'échéance théorique, pas l'instant d'exécution.
    /// </summary>
    public Result Expire(DateTimeOffset now)
    {
        if (Status != OrderStatus.ReadyForPickup)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can only expire when it is ready for pickup."));
        }

        if (ReadyForPickupAt is null)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidReadyForPickupTime",
                    "Order cannot expire because the ready-for-pickup time is missing."));
        }

        var expirationTime =
            ReadyForPickupAt.Value + NormalPickupWindow;

        if (now < expirationTime)
        {
            return Result.Failure(
                new Error(
                    "Order.PickupWindowNotExpired",
                    "The normal pickup window has not expired yet."));
        }

        MarkExpired(expirationTime);

        return Result.Success();
    }

    private void MarkExpired(DateTimeOffset expirationTime)
    {
        Status = OrderStatus.Expired;
        ExpiredAt = expirationTime;
        AddEvent(OrderEventTypes.Expired, expirationTime, "system");
    }

    /// <summary>
    /// BR-543 : annulation possible uniquement en <see cref="OrderStatus.Pending"/>
    /// ou <see cref="OrderStatus.Confirmed"/>. La restitution de quantité et le
    /// remboursement sont orchestrés par la couche application (BR-544).
    /// </summary>
    public Result Cancel(DateTimeOffset now)
    {
        if (Status != OrderStatus.Pending &&
            Status != OrderStatus.Confirmed)
        {
            return Result.Failure(
                new Error(
                    "Order.CannotCancel",
                    "Order can only be cancelled while pending or confirmed."));
        }

        Status = OrderStatus.Cancelled;
        CancelledAt = now;

        return Result.Success();
    }

    public Result RefundPayment()
    {
        return RefundPayment(DateTimeOffset.UtcNow);
    }

    public Result RefundPayment(DateTimeOffset now)
    {
        if (PaymentStatus != PaymentStatus.Validated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Only a validated payment can be refunded."));
        }

        PaymentStatus = PaymentStatus.Refunded;
        RefundedAt = now;
        return Result.Success();
    }

    public Result FailPayment()
    {
        if (PaymentStatus != PaymentStatus.Initiated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment cannot be marked as failed in its current status."));
        }

        PaymentStatus = PaymentStatus.Failed;

        return Result.Success();
    }

    public Result ValidatePayment()
    {
        if (PaymentStatus != PaymentStatus.Initiated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment cannot be validated in its current status."));
        }

        PaymentStatus = PaymentStatus.Validated;

        return Result.Success();
    }

    /// <summary>
    /// Valide le paiement d'une commande encore active (BR-500, BR-505).
    /// Le statut de paiement reste distinct du statut opérationnel (BR-502).
    /// </summary>
    public Result ValidatePayment(PaymentMethod method, DateTimeOffset now)
    {
        if (!Enum.IsDefined(method))
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentMethod",
                    "Unknown payment method."));
        }

        if (Status is OrderStatus.Cancelled or OrderStatus.Completed)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order can no longer be paid."));
        }

        var result = ValidatePayment();

        if (result.IsFailure)
        {
            return result;
        }

        PaymentMethod = method;
        PaidAt = now;

        return Result.Success();
    }

    /// <summary>Mémorise la référence du paiement chez le prestataire (BR-541).</summary>
    public void AttachPaymentReference(string? reference)
    {
        if (!string.IsNullOrWhiteSpace(reference))
        {
            PaymentReference = reference.Trim();
        }
    }

    public Result RequirePaymentIntervention()
    {
        if (PaymentStatus != PaymentStatus.Initiated)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidPaymentStatus",
                    "Payment cannot require intervention in its current status."));
        }

        PaymentStatus = PaymentStatus.RequiresIntervention;

        return Result.Success();
    }

    public Result Complete(
        string pickupCode,
        DateTimeOffset now)
    {
        if (Status == OrderStatus.ReadyForPickup)
        {
            if (ReadyForPickupAt is null)
            {
                return Result.Failure(
                    new Error(
                        "Order.InvalidReadyForPickupTime",
                        "Order cannot be completed because the ready-for-pickup time is missing."));
            }

            var normalWindowEnd = ReadyForPickupAt.Value + NormalPickupWindow;

            if (now >= normalWindowEnd)
            {
                // BR-441 : même règle que le traitement périodique.
                MarkExpired(normalWindowEnd);
            }
        }

        if (Status != OrderStatus.ReadyForPickup &&
            Status != OrderStatus.Expired)
        {
            return Result.Failure(
                new Error(
                    "Order.InvalidStatus",
                    "Order cannot be completed in its current status."));
        }

        if (PaymentStatus != PaymentStatus.Validated)
        {
            return Result.Failure(
                new Error(
                    "Order.PaymentNotValidated",
                    "Order cannot be completed because the payment has not been validated."));
        }

        if (FailedPickupAttempts >= MaxFailedPickupAttempts)
        {
            return Result.Failure(
                new Error(
                    "Order.PickupCodeLocked",
                    "Too many invalid pickup codes. The order is locked."));
        }

        if (!CodeMatches(pickupCode))
        {
            FailedPickupAttempts++;

            return Result.Failure(
                new Error(
                    "Order.InvalidPickupCode",
                    "The pickup code is invalid."));
        }

        if (Status == OrderStatus.Expired)
        {
            if (ExpiredAt is null)
            {
                return Result.Failure(
                    new Error(
                        "Order.InvalidExpirationTime",
                        "Expired order cannot be completed because the expiration time is missing."));
            }

            if (now > ExpiredAt.Value + LatePickupWindow)
            {
                return Result.Failure(
                    new Error(
                        "Order.PickupWindowExpired",
                        "The late pickup window has expired."));
            }
        }

        Status = OrderStatus.Completed;

        return Result.Success();
    }

    private bool CodeMatches(string? candidate)
    {
        var expected = Encoding.UTF8.GetBytes(PickupCode);
        var actual = Encoding.UTF8.GetBytes((candidate ?? string.Empty).Trim());

        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
