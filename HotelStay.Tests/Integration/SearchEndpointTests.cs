using System.Net;
using HotelStay.Tests.Support;

namespace HotelStay.Tests.Integration;

public sealed class SearchEndpointTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public SearchEndpointTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Search_MissingDestination_Returns400()
    {
        var response = await _client.GetAsync("/hotels/search?checkIn=2026-07-10&checkOut=2026-07-12");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await JsonHelpers.ReadAsAsync<ApiErrorResponse>(response);
        Assert.Equal("VALIDATION_ERROR", payload.Code);
        Assert.Contains("destination is required", payload.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Search_CheckOutNotAfterCheckIn_Returns400()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await JsonHelpers.ReadAsAsync<ApiErrorResponse>(response);
        Assert.Contains("checkOut must be after checkIn", payload.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Search_ProviderNormalization_IsCorrectForPremierAndBudget()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-12");
        response.EnsureSuccessStatusCode();

        var offers = await JsonHelpers.ReadAsAsync<List<SearchHotelResponse>>(response);
        Assert.Equal(6, offers.Count);
        Assert.Equal(3, offers.Count(o => o.Provider == "PremierStays"));
        Assert.Equal(3, offers.Count(o => o.Provider == "BudgetNests"));

        var premier = offers.Single(o => o.Provider == "PremierStays" && o.RoomType == "Deluxe");
        Assert.Equal("Deluxe", premier.RoomType);
        Assert.Equal(180.00m, premier.PerNightRate);
        Assert.Equal(360.00m, premier.TotalStayPrice);
        Assert.Equal("FreeCancellation", premier.CancellationPolicy.Type);
        Assert.Equal(5, premier.StarRating);
        Assert.Contains("WiFi", premier.Amenities);

        var budgetStandard = offers.Single(o => o.Provider == "BudgetNests" && o.RoomType == "Standard");
        Assert.Equal("Standard", budgetStandard.RoomType);
        Assert.Equal(65.00m, budgetStandard.PerNightRate);
        Assert.Equal(130.00m, budgetStandard.TotalStayPrice);
        Assert.Equal("Flexible", budgetStandard.CancellationPolicy.Type);
        Assert.Null(budgetStandard.StarRating);
        Assert.Empty(budgetStandard.Amenities);
    }

    [Fact]
    public async Task Search_HyderabadStandardRoomTypeFilter_ReturnsBothProviders()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Hyderabad&checkIn=2026-07-10&checkOut=2026-07-12&roomType=Standard");
        response.EnsureSuccessStatusCode();

        var offers = await JsonHelpers.ReadAsAsync<List<SearchHotelResponse>>(response);
        Assert.Equal(2, offers.Count);
        Assert.All(offers, offer => Assert.Equal("Standard", offer.RoomType));
        Assert.Contains(offers, offer => offer.Provider == "PremierStays");
        Assert.Contains(offers, offer => offer.Provider == "BudgetNests");
    }

    [Fact]
    public async Task Search_OptionalRoomTypeFilter_IsApplied()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-12&roomType=Deluxe");
        response.EnsureSuccessStatusCode();

        var offers = await JsonHelpers.ReadAsAsync<List<SearchHotelResponse>>(response);
        Assert.Equal(2, offers.Count);
        Assert.All(offers, offer => Assert.Equal("Deluxe", offer.RoomType));
        Assert.Contains(offers, offer => offer.Provider == "PremierStays");
        Assert.Contains(offers, offer => offer.Provider == "BudgetNests");
    }

    [Fact]
    public async Task Search_TotalPrice_IsPerNightTimesNights()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-13");
        response.EnsureSuccessStatusCode();

        var offers = await JsonHelpers.ReadAsAsync<List<SearchHotelResponse>>(response);
        Assert.All(offers, offer => Assert.Equal(offer.PerNightRate * 3, offer.TotalStayPrice));
    }

    [Fact]
    public async Task Search_IsDeterministic_ForSameInputs()
    {
        var first = await _client.GetAsync("/hotels/search?destination=Tokyo&checkIn=2026-07-20&checkOut=2026-07-22");
        var second = await _client.GetAsync("/hotels/search?destination=Tokyo&checkIn=2026-07-20&checkOut=2026-07-22");
        first.EnsureSuccessStatusCode();
        second.EnsureSuccessStatusCode();

        var firstPayload = await first.Content.ReadAsStringAsync();
        var secondPayload = await second.Content.ReadAsStringAsync();

        Assert.Equal(firstPayload, secondPayload);
    }
}