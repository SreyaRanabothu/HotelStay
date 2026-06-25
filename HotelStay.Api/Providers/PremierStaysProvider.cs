using HotelStay.Api.Domain;
using HotelStay.Api.Infrastructure;

namespace HotelStay.Api.Providers;

public sealed class PremierStaysProvider : IHotelProvider
{
    private const string ProviderName = "PremierStays";

    private static readonly PremierStaysRecord[] Records =
    [
        // Paris
        new("PS-101", "Premier Paris Standard", "Paris", RoomType.Standard, 140.00m, true, 4, ["WiFi", "Parking"]),
        new("PS-100", "Premier Paris Downtown", "Paris", RoomType.Deluxe, 180.00m, true, 5, ["WiFi", "Breakfast", "Gym"]),
        new("PS-102", "Premier Paris Luxury", "Paris", RoomType.Suite, 280.00m, true, 5, ["WiFi", "Breakfast", "Spa"]),
        // Hyderabad
        new("PS-200", "Premier Hyderabad Standard", "Hyderabad", RoomType.Standard, 110.00m, true, 4, ["WiFi", "Parking", "Breakfast"]),
        new("PS-201", "Premier Hyderabad Deluxe", "Hyderabad", RoomType.Deluxe, 150.00m, true, 4, ["WiFi", "Gym", "Restaurant"]),
        new("PS-202", "Premier Hyderabad Suite", "Hyderabad", RoomType.Suite, 220.00m, true, 5, ["WiFi", "Spa", "Pool"]),
        // Delhi
        new("PS-250", "Premier Delhi Standard", "Delhi", RoomType.Standard, 125.00m, true, 4, ["WiFi", "Business Center"]),
        new("PS-251", "Premier Delhi Heights", "Delhi", RoomType.Deluxe, 160.00m, true, 4, ["WiFi", "Gym", "Restaurant"]),
        new("PS-252", "Premier Delhi Grand", "Delhi", RoomType.Suite, 250.00m, true, 5, ["WiFi", "Spa", "Rooftop"]),
        // Tokyo
        new("PS-301", "Premier Tokyo Standard", "Tokyo", RoomType.Standard, 200.00m, true, 4, ["WiFi", "Breakfast"]),
        new("PS-302", "Premier Tokyo Modern", "Tokyo", RoomType.Deluxe, 240.00m, true, 5, ["WiFi", "Gym", "Spa"]),
        new("PS-300", "Premier Tokyo Skyline", "Tokyo", RoomType.Suite, 320.00m, true, 5, ["WiFi", "Spa", "Pool"]),
        // New York
        new("PS-401", "Premier New York Standard", "New York", RoomType.Standard, 190.00m, true, 4, ["WiFi", "Business Center"]),
        new("PS-400", "Premier New York Deluxe", "New York", RoomType.Deluxe, 260.00m, true, 5, ["WiFi", "Gym", "Restaurant"]),
        new("PS-402", "Premier New York Suite", "New York", RoomType.Suite, 380.00m, true, 5, ["WiFi", "Spa", "Concierge"])
    ];

    private readonly IReservationStore _reservationStore;

    public PremierStaysProvider(IReservationStore reservationStore)
    {
        _reservationStore = reservationStore;
    }

    public string Name => ProviderName;

    public Task<IReadOnlyList<HotelOffer>> SearchAsync(HotelSearchRequest request, CancellationToken cancellationToken)
    {
        var offers = Records
            .Where(r => r.Destination.Equals(request.Destination, StringComparison.OrdinalIgnoreCase))
            .Select(r => new HotelOffer
            {
                OfferId = OfferIdCodec.Build(ProviderName, r.HotelId, r.RoomType, request.CheckIn, request.CheckOut),
                Provider = ProviderName,
                HotelName = r.HotelName,
                SourceHotelId = r.HotelId,
                Destination = r.Destination,
                RoomType = r.RoomType,
                PerNightRate = r.PerNightRate,
                IsAvailable = true,
                StarRating = r.StarRating,
                Amenities = r.Amenities,
                CancellationPolicy = r.FreeCancellation
                    ? new CancellationPolicy
                    {
                        Type = CancellationPolicyType.FreeCancellation,
                        Description = "Free cancellation up to 48h before check-in"
                    }
                    : new CancellationPolicy
                    {
                        Type = CancellationPolicyType.NonRefundable,
                        Description = "Non-refundable"
                    }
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
            throw new InvalidOperationException("Selected offer was not found for PremierStays.");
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

    private sealed record PremierStaysRecord(
        string HotelId,
        string HotelName,
        string Destination,
        RoomType RoomType,
        decimal PerNightRate,
        bool FreeCancellation,
        int StarRating,
        string[] Amenities);
}