using System.Net;
using System.Text;
using System.Text.Json;
using HotelStay.Tests.Support;

namespace HotelStay.Tests.Integration;

public sealed class ReservationEndpointTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;

    public ReservationEndpointTests(ApiTestFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Reserve_DocumentValidationMatrix_IsEnforced()
    {
        var internationalInvalid = await PostReserveAsync(new
        {
            offerId = "PremierStays|PS-100|Deluxe|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "Alex Carter",
            documentType = "NationalId",
            documentNumber = "N-123"
        });

        Assert.Equal((HttpStatusCode)422, internationalInvalid.StatusCode);
        var invalidPayload = await JsonHelpers.ReadAsAsync<ApiErrorResponse>(internationalInvalid);
        Assert.Equal("DOCUMENT_TYPE_MISMATCH", invalidPayload.Code);
        Assert.Contains("Passport is required for international destination Paris", invalidPayload.Message, StringComparison.Ordinal);

        var internationalValid = await PostReserveAsync(new
        {
            offerId = "PremierStays|PS-100|Deluxe|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "Alex Carter",
            documentType = "Passport",
            documentNumber = "P1234567"
        });

        Assert.Equal(HttpStatusCode.Created, internationalValid.StatusCode);

        var domesticValid = await PostReserveAsync(new
        {
            offerId = "PremierStays|PS-200|Standard|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Hyderabad",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "Jamie Lee",
            documentType = "NationalId",
            documentNumber = "ID-455"
        });

        Assert.Equal(HttpStatusCode.Created, domesticValid.StatusCode);
    }

    [Fact]
    public async Task Reserve_CreatedReservation_CanBeFetchedByReference()
    {
        var reserveResponse = await PostReserveAsync(new
        {
            offerId = "PremierStays|PS-100|Deluxe|2026-07-10|2026-07-12",
            provider = "PremierStays",
            destination = "Paris",
            checkIn = "2026-07-10",
            checkOut = "2026-07-12",
            guestName = "Alex Carter",
            documentType = "Passport",
            documentNumber = "P1234567"
        });

        Assert.Equal(HttpStatusCode.Created, reserveResponse.StatusCode);
        var created = await JsonHelpers.ReadAsAsync<ReservationResponse>(reserveResponse);

        var lookupResponse = await _client.GetAsync($"/hotels/reservation/{created.Reference}");
        lookupResponse.EnsureSuccessStatusCode();

        var lookedUp = await JsonHelpers.ReadAsAsync<ReservationResponse>(lookupResponse);
        Assert.Equal(created.Reference, lookedUp.Reference);
        Assert.Equal(created.Provider, lookedUp.Provider);
        Assert.Equal(created.TotalStayPrice, lookedUp.TotalStayPrice);
        Assert.Equal(created.CancellationPolicy.Description, lookedUp.CancellationPolicy.Description);
    }

    [Fact]
    public async Task Reserve_ReferencesAreDeterministicAndIncrementPerProvider()
    {
        var firstResponse = await PostReserveAsync(new
        {
            offerId = "BudgetNests|BN-101|Standard|2026-08-01|2026-08-03",
            provider = "BudgetNests",
            destination = "Paris",
            checkIn = "2026-08-01",
            checkOut = "2026-08-03",
            guestName = "Casey",
            documentType = "Passport",
            documentNumber = "P101"
        });
        firstResponse.EnsureSuccessStatusCode();
        var first = await JsonHelpers.ReadAsAsync<ReservationResponse>(firstResponse);

        var secondResponse = await PostReserveAsync(new
        {
            offerId = "BudgetNests|BN-101|Standard|2026-08-05|2026-08-07",
            provider = "BudgetNests",
            destination = "Paris",
            checkIn = "2026-08-05",
            checkOut = "2026-08-07",
            guestName = "Morgan",
            documentType = "Passport",
            documentNumber = "P102"
        });
        secondResponse.EnsureSuccessStatusCode();
        var second = await JsonHelpers.ReadAsAsync<ReservationResponse>(secondResponse);

        Assert.StartsWith("R-BUDGETNESTS-", first.Reference, StringComparison.Ordinal);
        Assert.StartsWith("R-BUDGETNESTS-", second.Reference, StringComparison.Ordinal);

        var firstNumber = int.Parse(first.Reference.Split('-').Last());
        var secondNumber = int.Parse(second.Reference.Split('-').Last());
        Assert.Equal(firstNumber + 1, secondNumber);
    }

    private Task<HttpResponseMessage> PostReserveAsync(object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        return _client.PostAsync("/hotels/reserve", content);
    }
}