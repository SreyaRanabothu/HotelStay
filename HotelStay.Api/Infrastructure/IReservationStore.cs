using HotelStay.Api.Domain;

namespace HotelStay.Api.Infrastructure;

public interface IReservationStore
{
    string NextReference(string providerName);

    void Save(Reservation reservation);

    Reservation? Get(string reference);
}