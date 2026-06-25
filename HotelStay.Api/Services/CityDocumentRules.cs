using HotelStay.Api.Domain;

namespace HotelStay.Api.Services;

public enum CityCategory
{
    Domestic,
    International
}

public interface ICityDocumentRules
{
    bool TryGetCategory(string destination, out CityCategory category);

    bool IsDocumentValid(string destination, DocumentType documentType, out string? errorMessage);
}

public sealed class CityDocumentRules : ICityDocumentRules
{
    private static readonly HashSet<string> DomesticCities = new(StringComparer.OrdinalIgnoreCase)
    {
        "Hyderabad",
        "Delhi"
    };

    private static readonly HashSet<string> InternationalCities = new(StringComparer.OrdinalIgnoreCase)
    {
        "Paris",
        "Tokyo",
        "New York"
    };

    public bool TryGetCategory(string destination, out CityCategory category)
    {
        if (DomesticCities.Contains(destination))
        {
            category = CityCategory.Domestic;
            return true;
        }

        if (InternationalCities.Contains(destination))
        {
            category = CityCategory.International;
            return true;
        }

        category = default;
        return false;
    }

    public bool IsDocumentValid(string destination, DocumentType documentType, out string? errorMessage)
    {
        if (!TryGetCategory(destination, out var category))
        {
            errorMessage = $"Unknown destination '{destination}'.";
            return false;
        }

        if (category == CityCategory.International && documentType != DocumentType.Passport)
        {
            errorMessage = $"Passport is required for international destination {destination}";
            return false;
        }

        errorMessage = null;
        return true;
    }
}