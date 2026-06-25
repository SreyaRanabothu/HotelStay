using System.Text.Json;

namespace HotelStay.Tests.Support;

public static class JsonHelpers
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task<T> ReadAsAsync<T>(HttpResponseMessage response)
    {
        await using var stream = await response.Content.ReadAsStreamAsync();
        var value = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions);
        if (value is null)
        {
            throw new InvalidOperationException("Response payload was null.");
        }

        return value;
    }
}