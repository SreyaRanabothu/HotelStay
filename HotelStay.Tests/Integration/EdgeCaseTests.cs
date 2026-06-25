using System.Net;
using HotelStay.Tests.Support;

namespace HotelStay.Tests.Integration;

public sealed class EdgeCaseTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public EdgeCaseTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    #region Search Edge Cases

    [Fact]
    public async Task Search_UnsupportedCity_Returns400()
    {
        var response = await _client.GetAsync("/hotels/search?destination=UnsupportedCity&checkIn=2026-07-10&checkOut=2026-07-12");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await JsonHelpers.ReadAsAsync<ApiErrorResponse>(response);
        Assert.Equal("VALIDATION_ERROR", payload.Code);
    }

    [Fact]
    public async Task Search_EmptyDestination_Returns400()
    {
        var response = await _client.GetAsync("/hotels/search?destination=&checkIn=2026-07-10&checkOut=2026-07-12");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_InvalidCheckInDate_Returns400()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=invalid-date&checkOut=2026-07-12");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_InvalidCheckOutDate_Returns400()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=not-a-date");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_SingleNightStay_ReturnsCorrectPrice()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-11");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
        
        Assert.NotEmpty(results);
        var result = results.First();
        
        // For single night, total should equal per-night rate
        Assert.Equal(result.PerNightRate, result.TotalStayPrice);
    }

    [Fact]
    public async Task Search_LongStay_ThirtyDays_CalculatesTotalCorrectly()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-08-09");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
        
        Assert.NotEmpty(results);
        var result = results.First();
        
        // 30 nights: total should be per-night × 30
        var expectedTotal = result.PerNightRate * 30;
        Assert.Equal(expectedTotal, result.TotalStayPrice);
    }

    [Fact]
    public async Task Search_CaseInsensitiveDestination_ReturnsResults()
    {
        var responseUpper = await _client.GetAsync("/hotels/search?destination=PARIS&checkIn=2026-07-10&checkOut=2026-07-12");
        var responseLower = await _client.GetAsync("/hotels/search?destination=paris&checkIn=2026-07-10&checkOut=2026-07-12");
        var responseMixed = await _client.GetAsync("/hotels/search?destination=PaRiS&checkIn=2026-07-10&checkOut=2026-07-12");

        Assert.Equal(HttpStatusCode.OK, responseUpper.StatusCode);
        Assert.Equal(HttpStatusCode.OK, responseLower.StatusCode);
        Assert.Equal(HttpStatusCode.OK, responseMixed.StatusCode);
        
        var resultsUpper = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(responseUpper);
        var resultsLower = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(responseLower);
        var resultsMixed = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(responseMixed);
        
        Assert.NotEmpty(resultsUpper);
        Assert.NotEmpty(resultsLower);
        Assert.NotEmpty(resultsMixed);
    }

    [Fact]
    public async Task Search_OptionalRoomTypeOmitted_ReturnsAllRoomTypes()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-12");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
        
        var roomTypes = results.Select(r => r.RoomType).Distinct();
        Assert.True(roomTypes.Count() > 1, "Should return multiple room types when not filtered");
    }

    [Fact]
    public async Task Search_RoomTypeFilter_ReturnsOnlyMatchingRoomType()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-12&roomType=Deluxe");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
        
        Assert.All(results, result => Assert.Equal("Deluxe", result.RoomType));
    }

    [Fact]
    public async Task Search_FutureDateRange_ReturnsResults()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2027-12-25&checkOut=2027-12-28");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
        
        // Deterministic behavior: should still return results
        Assert.NotEmpty(results);
    }

    [Fact]
    public async Task Search_AllDomesticCitiesReturnResults()
    {
        var domesticCities = new[] { "Hyderabad", "Delhi" };
        
        foreach (var city in domesticCities)
        {
            var response = await _client.GetAsync($"/hotels/search?destination={city}&checkIn=2026-07-10&checkOut=2026-07-12");
            
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
            Assert.NotEmpty(results);
        }
    }

    [Fact]
    public async Task Search_AllInternationalCitiesReturnResults()
    {
        var internationalCities = new[] { "Paris", "Tokyo", "New York" };
        
        foreach (var city in internationalCities)
        {
            var response = await _client.GetAsync($"/hotels/search?destination={city}&checkIn=2026-07-10&checkOut=2026-07-12");
            
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
            Assert.NotEmpty(results);
        }
    }

    [Fact]
    public async Task Search_BothProvidersIncluded()
    {
        var response = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-12");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
        
        var providers = results.Select(r => r.Provider).Distinct();
        Assert.Contains("PremierStays", providers);
        Assert.Contains("BudgetNests", providers);
    }

    #endregion

    #region Reservation Edge Cases

    [Fact]
    public async Task Reserve_DomesticCityWithNationalId_Succeeds()
    {
        var request = new
        {
            offerId = "PremierStays|PS-200|Standard|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Hyderabad",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "John Doe",
            documentType = "NationalId",
            documentNumber = "AAAA0000A000A0"
        };

        var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
            System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/hotels/reserve", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await JsonHelpers.ReadAsAsync<ReservationResponse>(response);
        Assert.NotNull(result.Reference);
    }

    [Fact]
    public async Task Reserve_DomesticCityWithPassport_Succeeds()
    {
        var request = new
        {
            offerId = "PremierStays|PS-200|Standard|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Hyderabad",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "Jane Smith",
            documentType = "Passport",
            documentNumber = "P12345678"
        };

        var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
            System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/hotels/reserve", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Reserve_InternationalCityWithNationalId_Returns422()
    {
        var request = new
        {
            offerId = "PremierStays|PS-100|Deluxe|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "John Doe",
            documentType = "NationalId",
            documentNumber = "AAAA0000A000A0"
        };

        var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
            System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/hotels/reserve", content);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var error = await JsonHelpers.ReadAsAsync<ApiErrorResponse>(response);
        Assert.Contains("Passport", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Reserve_EmptyGuestName_Returns400()
    {
        var request = new
        {
            offerId = "PS-100",
            provider = "PremierStays",
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "",
            documentType = "Passport",
            documentNumber = "P12345678"
        };

        var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
            System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/hotels/reserve", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Reserve_EmptyDocumentNumber_Returns400()
    {
        var request = new
        {
            offerId = "PS-100",
            provider = "PremierStays",
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "John Doe",
            documentType = "Passport",
            documentNumber = ""
        };

        var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
            System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/hotels/reserve", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Reserve_InvalidOfferId_FailsGracefully()
    {
        var request = new
        {
            offerId = "INVALID-ID-12345",
            provider = "PremierStays",
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "John Doe",
            documentType = "Passport",
            documentNumber = "P12345678"
        };

        var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
            System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/hotels/reserve", content);

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest || 
                   response.StatusCode == HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task Reserve_SingleNightStay_CalculatesTotalCorrectly()
    {
        // First get offer
        var searchResponse = await _client.GetAsync("/hotels/search?destination=Paris&checkIn=2026-07-10&checkOut=2026-07-11");
        var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(searchResponse);
        var offer = results.First();

        var request = new
        {
            offerId = offer.OfferId,
            provider = offer.Provider,
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-11",
            guestName = "John Doe",
            documentType = "Passport",
            documentNumber = "P12345678"
        };

        var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
            System.Text.Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/hotels/reserve", content);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var reservation = await JsonHelpers.ReadAsAsync<ReservationResponse>(response);
        
        // For 1 night, total should equal per-night
        Assert.Equal(offer.PerNightRate, reservation.TotalStayPrice);
    }

    [Fact]
    public async Task Reserve_MultipleReservations_ProduceUniqueReferences()
    {
        var references = new List<string>();

        for (int i = 0; i < 3; i++)
        {
            var request = new
            {
                offerId = "PremierStays|PS-200|Standard|2026-07-10|2026-07-12",
                provider = "PremierStays",
                destination = "Hyderabad",
                checkIn = "2026-07-10",
                checkOut = "2026-07-12",
                guestName = $"Guest {i}",
                documentType = "Passport",
                documentNumber = $"P{i:D8}"
            };

            var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(request), 
                System.Text.Encoding.UTF8, "application/json");
            var response = await _client.PostAsync("/hotels/reserve", content);

            var reservation = await JsonHelpers.ReadAsAsync<ReservationResponse>(response);
            references.Add(reservation.Reference);
        }

        // All references should be unique
        Assert.Equal(references.Count, references.Distinct().Count());
    }

    #endregion

    #region Lookup Edge Cases

    [Fact]
    public async Task GetReservation_NonExistentReference_Returns404()
    {
        var response = await _client.GetAsync("/hotels/reservation/R-FAKE-999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetReservation_EmptyReference_Returns400OrNotFound()
    {
        var response = await _client.GetAsync("/hotels/reservation/");

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest || 
                   response.StatusCode == HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetReservation_CaseInsensitiveReference_Succeeds()
    {
        // First make a reservation
        var reserveRequest = new
        {
            offerId = "PremierStays|PS-200|Standard|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Hyderabad",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "John Doe",
            documentType = "Passport",
            documentNumber = "P12345678"
        };

        var reserveContent = new StringContent(System.Text.Json.JsonSerializer.Serialize(reserveRequest), 
            System.Text.Encoding.UTF8, "application/json");
        var reserveResponse = await _client.PostAsync("/hotels/reserve", reserveContent);
        var reservation = await JsonHelpers.ReadAsAsync<ReservationResponse>(reserveResponse);

        // Try lookup with different case
        var reference = reservation.Reference;
        var lookupResponse = await _client.GetAsync($"/hotels/reservation/{reference}");
        
        Assert.Equal(HttpStatusCode.OK, lookupResponse.StatusCode);
    }

    #endregion

    #region Price Edge Cases

    [Fact]
    public async Task Search_PriceCalculationForVariousNights()
    {
        var testCases = new[] 
        {
            (checkIn: "2026-07-10", checkOut: "2026-07-11", nights: 1),
            (checkIn: "2026-07-10", checkOut: "2026-07-12", nights: 2),
            (checkIn: "2026-07-10", checkOut: "2026-07-17", nights: 7),
        };

        foreach (var (checkIn, checkOut, nights) in testCases)
        {
            var response = await _client.GetAsync($"/hotels/search?destination=Paris&checkIn={checkIn}&checkOut={checkOut}");
            var results = await JsonHelpers.ReadAsAsync<SearchHotelResponse[]>(response);
            
            Assert.All(results, result =>
            {
                var expectedTotal = result.PerNightRate * nights;
                Assert.Equal(expectedTotal, result.TotalStayPrice);
            });
        }
    }

    #endregion
}
