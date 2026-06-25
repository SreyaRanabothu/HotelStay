using System.Collections.Concurrent;
using HotelStay.Api.Domain;

namespace HotelStay.Api.Infrastructure;

public sealed class InMemoryReservationStore : IReservationStore
{
    private readonly ConcurrentDictionary<string, Reservation> _reservations = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _providerCounters = new(StringComparer.OrdinalIgnoreCase);

    public string NextReference(string providerName)
    {
        var next = _providerCounters.AddOrUpdate(providerName, 1, (_, current) => current + 1);
        return $"R-{providerName.ToUpperInvariant()}-{next:000000}";
    }

    public void Save(Reservation reservation)
    {
        _reservations[reservation.Reference] = reservation;
    }

    public Reservation? Get(string reference)
    {
        return _reservations.TryGetValue(reference, out var reservation) ? reservation : null;
    }
}