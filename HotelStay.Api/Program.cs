using HotelStay.Api.Contracts;
using HotelStay.Api.Domain;
using HotelStay.Api.Infrastructure;
using HotelStay.Api.Providers;
using HotelStay.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
	options.AddPolicy("UiLocal", policy =>
	{
		policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
			.AllowAnyHeader()
			.AllowAnyMethod();
	});
});

builder.Services.AddSingleton<IReservationStore, InMemoryReservationStore>();
builder.Services.AddSingleton<ICityDocumentRules, CityDocumentRules>();
builder.Services.AddScoped<IHotelProvider, PremierStaysProvider>();
builder.Services.AddScoped<IHotelProvider, BudgetNestsProvider>();

var app = builder.Build();

app.UseCors("UiLocal");

app.MapGet("/", () => Results.Ok(new { message = "HotelStay API" }));

app.MapGet("/hotels/search", async (
	string? destination,
	string? checkIn,
	string? checkOut,
	string? roomType,
	IEnumerable<IHotelProvider> providers,
	ICityDocumentRules cityDocumentRules,
	CancellationToken cancellationToken) =>
{
	if (string.IsNullOrWhiteSpace(destination))
	{
		return Results.BadRequest(ErrorFactory.Validation("destination is required", "destination", "required"));
	}

	if (string.IsNullOrWhiteSpace(checkIn))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkIn is required", "checkIn", "required"));
	}

	if (string.IsNullOrWhiteSpace(checkOut))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkOut is required", "checkOut", "required"));
	}

	if (!DateOnly.TryParse(checkIn, out var checkInDate))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkIn must be a valid date", "checkIn", "invalid format"));
	}

	if (!DateOnly.TryParse(checkOut, out var checkOutDate))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkOut must be a valid date", "checkOut", "invalid format"));
	}

	if (checkOutDate <= checkInDate)
	{
		return Results.BadRequest(ErrorFactory.Validation("checkOut must be after checkIn", "checkOut", "must be after checkIn"));
	}

	var trimmedDestination = destination.Trim();
	if (!cityDocumentRules.TryGetCategory(trimmedDestination, out _))
	{
		return Results.BadRequest(ErrorFactory.Validation($"destination '{trimmedDestination}' is not supported", "destination", "unsupported destination"));
	}

	RoomType? normalizedRoomType = null;
	if (!string.IsNullOrWhiteSpace(roomType))
	{
		if (!Enum.TryParse<RoomType>(roomType, true, out var parsedRoomType))
		{
			return Results.BadRequest(ErrorFactory.Validation("roomType is invalid", "roomType", "allowed values: Standard, Deluxe, Suite"));
		}

		normalizedRoomType = parsedRoomType;
	}

	var request = new HotelSearchRequest
	{
		Destination = destination.Trim(),
		CheckIn = checkInDate,
		CheckOut = checkOutDate,
		RoomType = normalizedRoomType
	};

	var searchTasks = providers.Select(p => p.SearchAsync(request, cancellationToken));
	var providerResults = await Task.WhenAll(searchTasks);

	var offers = providerResults
		.SelectMany(r => r)
		.Where(o => !o.Provider.Equals("BudgetNests", StringComparison.OrdinalIgnoreCase) || o.IsAvailable)
		.ToList();

	if (normalizedRoomType is not null)
	{
		offers = offers.Where(o => o.RoomType == normalizedRoomType.Value).ToList();
	}

	var nights = (checkOutDate.ToDateTime(TimeOnly.MinValue) - checkInDate.ToDateTime(TimeOnly.MinValue)).Days;

	var response = offers
		.Select(o => new SearchHotelResponse(
			o.OfferId,
			o.Provider,
			o.HotelName,
			o.Destination,
			o.RoomType.ToString(),
			o.PerNightRate,
			o.PerNightRate * nights,
			new CancellationPolicyResponse(o.CancellationPolicy.Type.ToString(), o.CancellationPolicy.Description),
			o.StarRating,
			o.Amenities))
		.ToList();

	return Results.Ok(response);
});

app.MapPost("/hotels/reserve", async (
	ReserveHotelRequest request,
	IEnumerable<IHotelProvider> providers,
	ICityDocumentRules cityDocumentRules,
	CancellationToken cancellationToken) =>
{
	var requiredCheck = ValidateRequiredReservationFields(request);
	if (requiredCheck is not null)
	{
		return requiredCheck;
	}

	if (!DateOnly.TryParse(request.CheckIn, out var checkInDate))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkIn must be a valid date", "checkIn", "invalid format"));
	}

	if (!DateOnly.TryParse(request.CheckOut, out var checkOutDate))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkOut must be a valid date", "checkOut", "invalid format"));
	}

	if (checkOutDate <= checkInDate)
	{
		return Results.BadRequest(ErrorFactory.Validation("checkOut must be after checkIn", "checkOut", "must be after checkIn"));
	}

	if (!Enum.TryParse<DocumentType>(request.DocumentType, true, out var documentType))
	{
		return Results.BadRequest(ErrorFactory.Validation("documentType is invalid", "documentType", "allowed values: Passport, NationalId"));
	}

	if (!cityDocumentRules.IsDocumentValid(request.Destination!, documentType, out var documentError))
	{
		return Results.Json(
			ErrorFactory.DocumentMismatch(documentError ?? "Document validation failed."),
			statusCode: StatusCodes.Status422UnprocessableEntity);
	}

	var provider = providers.FirstOrDefault(p => p.Name.Equals(request.Provider, StringComparison.OrdinalIgnoreCase));
	if (provider is null)
	{
		return Results.BadRequest(ErrorFactory.Validation($"Unknown provider '{request.Provider}'", "provider", "unsupported provider"));
	}

	var domainRequest = new ReservationRequest
	{
		OfferId = request.OfferId!,
		Provider = request.Provider!,
		Destination = request.Destination!,
		CheckIn = checkInDate,
		CheckOut = checkOutDate,
		GuestName = request.GuestName!,
		DocumentType = documentType,
		DocumentNumber = request.DocumentNumber!
	};

	try
	{
		var reservation = await provider.ReserveAsync(domainRequest, cancellationToken);
		var response = ToReservationResponse(reservation);
		return Results.Created($"/hotels/reservation/{response.Reference}", response);
	}
	catch (InvalidOperationException ex)
	{
		return Results.BadRequest(ErrorFactory.Validation(ex.Message, "offerId", "invalid offer selection"));
	}
});

app.MapGet("/hotels/reservation/{reference}", async (
	string reference,
	IEnumerable<IHotelProvider> providers,
	CancellationToken cancellationToken) =>
{
	foreach (var provider in providers)
	{
		var reservation = await provider.GetReservationAsync(reference, cancellationToken);
		if (reservation is not null)
		{
			return Results.Ok(ToReservationResponse(reservation));
		}
	}

	return Results.NotFound(new ApiErrorResponse("NOT_FOUND", $"Reservation '{reference}' was not found."));
});

app.Run();

static IResult? ValidateRequiredReservationFields(ReserveHotelRequest request)
{
	if (string.IsNullOrWhiteSpace(request.OfferId))
	{
		return Results.BadRequest(ErrorFactory.Validation("offerId is required", "offerId", "required"));
	}

	if (string.IsNullOrWhiteSpace(request.Provider))
	{
		return Results.BadRequest(ErrorFactory.Validation("provider is required", "provider", "required"));
	}

	if (string.IsNullOrWhiteSpace(request.Destination))
	{
		return Results.BadRequest(ErrorFactory.Validation("destination is required", "destination", "required"));
	}

	if (string.IsNullOrWhiteSpace(request.CheckIn))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkIn is required", "checkIn", "required"));
	}

	if (string.IsNullOrWhiteSpace(request.CheckOut))
	{
		return Results.BadRequest(ErrorFactory.Validation("checkOut is required", "checkOut", "required"));
	}

	if (string.IsNullOrWhiteSpace(request.GuestName))
	{
		return Results.BadRequest(ErrorFactory.Validation("guestName is required", "guestName", "required"));
	}

	if (string.IsNullOrWhiteSpace(request.DocumentType))
	{
		return Results.BadRequest(ErrorFactory.Validation("documentType is required", "documentType", "required"));
	}

	if (string.IsNullOrWhiteSpace(request.DocumentNumber))
	{
		return Results.BadRequest(ErrorFactory.Validation("documentNumber is required", "documentNumber", "required"));
	}

	return null;
}

static ReservationResponse ToReservationResponse(Reservation reservation)
{
	return new ReservationResponse(
		reservation.Reference,
		reservation.Provider,
		reservation.OfferId,
		reservation.GuestName,
		reservation.Destination,
		reservation.CheckIn.ToString("yyyy-MM-dd"),
		reservation.CheckOut.ToString("yyyy-MM-dd"),
		reservation.RoomType.ToString(),
		reservation.PerNightRate,
		reservation.TotalStayPrice,
		new CancellationPolicyResponse(
			reservation.CancellationPolicy.Type.ToString(),
			reservation.CancellationPolicy.Description));
}

static class ErrorFactory
{
	public static ApiErrorResponse Validation(string message, string field, string issue)
	{
		return new ApiErrorResponse(
			"VALIDATION_ERROR",
			message,
			[new ApiErrorDetail(field, issue)]);
	}

	public static ApiErrorResponse DocumentMismatch(string message)
	{
		return new ApiErrorResponse(
			"DOCUMENT_TYPE_MISMATCH",
			message,
			[new ApiErrorDetail("documentType", "does not satisfy destination rules")]);
	}
}

public partial class Program
{
}