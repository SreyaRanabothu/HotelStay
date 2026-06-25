namespace HotelStay.Api.Contracts;

public sealed record SearchHotelResponse(
    string OfferId,
    string Provider,
    string HotelName,
    string Destination,
    string RoomType,
    decimal PerNightRate,
    decimal TotalStayPrice,
    CancellationPolicyResponse CancellationPolicy,
    int? StarRating,
    string[] Amenities);

public sealed record CancellationPolicyResponse(string Type, string Description);

public sealed record ReserveHotelRequest(
    string? OfferId,
    string? Provider,
    string? Destination,
    string? CheckIn,
    string? CheckOut,
    string? GuestName,
    string? DocumentType,
    string? DocumentNumber);

public sealed record ReservationResponse(
    string Reference,
    string Provider,
    string OfferId,
    string GuestName,
    string Destination,
    string CheckIn,
    string CheckOut,
    string RoomType,
    decimal PerNightRate,
    decimal TotalStayPrice,
    CancellationPolicyResponse CancellationPolicy);

public sealed record ApiErrorResponse(string Code, string Message, IEnumerable<ApiErrorDetail>? Details = null);

public sealed record ApiErrorDetail(string Field, string Issue);