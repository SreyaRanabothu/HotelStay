using HotelStay.Api.Domain;

namespace HotelStay.Api.Providers;

public interface IHotelProvider
{
    string Name { get; }

    Task<IReadOnlyList<HotelOffer>> SearchAsync(HotelSearchRequest request, CancellationToken cancellationToken);

    Task<Reservation> ReserveAsync(ReservationRequest request, CancellationToken cancellationToken);

    Task<Reservation?> GetReservationAsync(string reference, CancellationToken cancellationToken);
}