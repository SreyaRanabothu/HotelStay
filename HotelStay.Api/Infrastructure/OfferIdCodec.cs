using HotelStay.Api.Domain;

namespace HotelStay.Api.Infrastructure;

public static class OfferIdCodec
{
    public static string Build(string provider, string hotelId, RoomType roomType, DateOnly checkIn, DateOnly checkOut)
    {
        return $"{provider}|{hotelId}|{roomType}|{checkIn:yyyy-MM-dd}|{checkOut:yyyy-MM-dd}";
    }
}