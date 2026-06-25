namespace HotelStay.Api.Domain;

public sealed class HotelSearchRequest
{
    public required string Destination { get; init; }

    public required DateOnly CheckIn { get; init; }

    public required DateOnly CheckOut { get; init; }

    public RoomType? RoomType { get; init; }
}

public sealed class CancellationPolicy
{
    public required CancellationPolicyType Type { get; init; }

    public required string Description { get; init; }
}

public sealed class HotelOffer
{
    public required string OfferId { get; init; }

    public required string Provider { get; init; }

    public required string HotelName { get; init; }

    public required string SourceHotelId { get; init; }

    public required string Destination { get; init; }

    public required RoomType RoomType { get; init; }

    public required decimal PerNightRate { get; init; }

    public required CancellationPolicy CancellationPolicy { get; init; }

    public required bool IsAvailable { get; init; }

    public int? StarRating { get; init; }

    public string[] Amenities { get; init; } = [];
}

public sealed class ReservationRequest
{
    public required string OfferId { get; init; }

    public required string Provider { get; init; }

    public required string Destination { get; init; }

    public required DateOnly CheckIn { get; init; }

    public required DateOnly CheckOut { get; init; }

    public required string GuestName { get; init; }

    public required DocumentType DocumentType { get; init; }

    public required string DocumentNumber { get; init; }
}

public sealed class Reservation
{
    public required string Reference { get; init; }

    public required string Provider { get; init; }

    public required string OfferId { get; init; }

    public required string GuestName { get; init; }

    public required string Destination { get; init; }

    public required DateOnly CheckIn { get; init; }

    public required DateOnly CheckOut { get; init; }

    public required RoomType RoomType { get; init; }

    public required decimal PerNightRate { get; init; }

    public required decimal TotalStayPrice { get; init; }

    public required CancellationPolicy CancellationPolicy { get; init; }

    public required DateTimeOffset CreatedAtUtc { get; init; }
}