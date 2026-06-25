using System.Text.Json.Serialization;
using HotelStay.Api.Domain;
using HotelStay.Api.Infrastructure;

namespace HotelStay.Api.Providers;

public sealed class BudgetNestsProvider : IHotelProvider
{
    private const string ProviderName = "BudgetNests";

    private static readonly BudgetNestsRecord[] Records =
    [
        // Paris
        new("BN-101", "Budget Paris Standard", "Paris", "standard", 65.00m, true, "flexible"),
        new("BN-100", "Budget Paris Central", "Paris", "deluxe", 95.00m, true, "flexible"),
        new("BN-102", "Budget Paris Suite", "Paris", "suite", 140.00m, true, "non_refundable"),
        // Hyderabad
        new("BN-200", "Budget Hyderabad Standard", "Hyderabad", "standard", 45.00m, true, "flexible"),
        new("BN-201", "Budget Hyderabad Deluxe", "Hyderabad", "deluxe", 65.00m, true, "flexible"),
        new("BN-202", "Budget Hyderabad Suite", "Hyderabad", "suite", 95.00m, true, "non_refundable"),
        // Delhi
        new("BN-250", "Budget Delhi Standard", "Delhi", "standard", 50.00m, true, "flexible"),
        new("BN-251", "Budget Delhi Deluxe", "Delhi", "deluxe", 70.00m, true, "non_refundable"),
        new("BN-252", "Budget Delhi Suite", "Delhi", "suite", 100.00m, true, "non_refundable"),
        // Tokyo
        new("BN-301", "Budget Tokyo Standard", "Tokyo", "standard", 85.00m, true, "flexible"),
        new("BN-302", "Budget Tokyo Deluxe", "Tokyo", "deluxe", 120.00m, true, "flexible"),
        new("BN-300", "Budget Tokyo Suite", "Tokyo", "suite", 160.00m, true, "non_refundable"),
        // New York
        new("BN-401", "Budget New York Standard", "New York", "standard", 95.00m, true, "flexible"),
        new("BN-400", "Budget New York Deluxe", "New York", "deluxe", 140.00m, true, "flexible"),
        new("BN-402", "Budget New York Suite", "New York", "suite", 190.00m, true, "non_refundable")
    ];

    private readonly IReservationStore _reservationStore;

    public BudgetNestsProvider(IReservationStore reservationStore)
    {
        _reservationStore = reservationStore;
    }

    public string Name => ProviderName;

    public Task<IReadOnlyList<HotelOffer>> SearchAsync(HotelSearchRequest request, CancellationToken cancellationToken)
    {
        var offers = Records
            .Where(r => r.Destination.Equals(request.Destination, StringComparison.OrdinalIgnoreCase))
            .Select(r =>
            {
                var roomType = ParseRoomType(r.RoomType);
                var cancellation = r.Cancellation.Equals("flexible", StringComparison.OrdinalIgnoreCase)
                    ? new CancellationPolicy
                    {
                        Type = CancellationPolicyType.Flexible,
                        Description = "Flexible up to 24h before check-in"
                    }
                    : new CancellationPolicy
                    {
                        Type = CancellationPolicyType.NonRefundable,
                        Description = "Non-refundable"
                    };

                return new HotelOffer
                {
                    OfferId = OfferIdCodec.Build(ProviderName, r.HotelId, roomType, request.CheckIn, request.CheckOut),
                    Provider = ProviderName,
                    HotelName = r.HotelName,
                    SourceHotelId = r.HotelId,
                    Destination = r.Destination,
                    RoomType = roomType,
                    PerNightRate = r.PerNightRate,
                    IsAvailable = r.Available,
                    StarRating = null,
                    Amenities = [],
                    CancellationPolicy = cancellation
                };
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<HotelOffer>>(offers);
    }

    public async Task<Reservation> ReserveAsync(ReservationRequest request, CancellationToken cancellationToken)
    {
        var offers = await SearchAsync(new HotelSearchRequest
        {
            Destination = request.Destination,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut
        }, cancellationToken);

        var selected = offers.FirstOrDefault(o => o.OfferId.Equals(request.OfferId, StringComparison.OrdinalIgnoreCase));
        if (selected is null)
        {
            throw new InvalidOperationException("Selected offer was not found for BudgetNests.");
        }

        if (!selected.IsAvailable)
        {
            throw new InvalidOperationException("Selected offer is not available.");
        }

        var nights = (request.CheckOut.ToDateTime(TimeOnly.MinValue) - request.CheckIn.ToDateTime(TimeOnly.MinValue)).Days;
        var total = selected.PerNightRate * nights;

        var reservation = new Reservation
        {
            Reference = _reservationStore.NextReference(ProviderName),
            Provider = ProviderName,
            OfferId = selected.OfferId,
            GuestName = request.GuestName,
            Destination = request.Destination,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut,
            RoomType = selected.RoomType,
            PerNightRate = selected.PerNightRate,
            TotalStayPrice = total,
            CancellationPolicy = selected.CancellationPolicy,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        _reservationStore.Save(reservation);
        return reservation;
    }

    public Task<Reservation?> GetReservationAsync(string reference, CancellationToken cancellationToken)
    {
        var reservation = _reservationStore.Get(reference);
        if (reservation is null || !reservation.Provider.Equals(ProviderName, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<Reservation?>(null);
        }

        return Task.FromResult<Reservation?>(reservation);
    }

    private static RoomType ParseRoomType(string roomType)
    {
        return roomType.ToLowerInvariant() switch
        {
            "standard" => RoomType.Standard,
            "deluxe" => RoomType.Deluxe,
            "suite" => RoomType.Suite,
            _ => throw new InvalidOperationException($"Unknown room type '{roomType}'.")
        };
    }

    private sealed record BudgetNestsRecord(
        [property: JsonPropertyName("hotel_id")] string HotelId,
        [property: JsonPropertyName("hotel_name")] string HotelName,
        [property: JsonPropertyName("destination")] string Destination,
        [property: JsonPropertyName("room_type")] string RoomType,
        [property: JsonPropertyName("per_night_rate")] decimal PerNightRate,
        [property: JsonPropertyName("available")] bool Available,
        [property: JsonPropertyName("cancellation")] string Cancellation);
}