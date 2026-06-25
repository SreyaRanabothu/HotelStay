# Hotel Stay Availability

Offline, deterministic hotel search and reservation challenge solution.

## Stack

- Backend: .NET 8 Minimal API
- Frontend: React + TypeScript + Vite
- Tests: xUnit + ASP.NET Core integration testing

## Repository Layout

- HotelStay.Api
- HotelStay.Tests
- hotel-stay-ui
- spec.md
- README.md
- prompts.md
- reflection.md

## Prerequisites

- .NET SDK 8.0+
- Node.js 20+
- npm 10+
- PowerShell (Windows)

## Clean Clone Setup

1. Clone the repository.
2. Open a terminal at the repository root.
3. Restore backend dependencies.
4. Install frontend dependencies.

```powershell
dotnet restore HotelStay.sln
Push-Location .\hotel-stay-ui
npm install
Pop-Location
```

## Run Backend

```powershell
dotnet run --project HotelStay.Api.csproj --urls http://localhost:5070
```

Backend base URL:

- http://localhost:5070

## Run Frontend

```powershell
Push-Location .\hotel-stay-ui
npm run dev -- --host 127.0.0.1 --port 5173
Pop-Location
```

Frontend URL:

- http://127.0.0.1:5173

## Run Tests

```powershell
dotnet test HotelStay.Tests
```

## Run Frontend Tests

```powershell
Push-Location .\hotel-stay-ui
npm run test
Pop-Location
```

Frontend tests use Vitest with React Testing Library. Run `npm run test:ui` for interactive test runner.

## Assumptions

- All provider data is deterministic and in-memory only.
- No persistence is used; restarting the API resets reservations and provider counters.
- City classification is fixed to:
  - Domestic: Hyderabad, Delhi
  - International: Paris, Tokyo, New York
- Reservation requests are expected to use offerId and provider from a prior search result.
- Price values are treated as plain numeric values without currency conversion.

## Known Limitations

- No authentication or authorization (intentionally out of scope).
- No database or durable reservation storage (intentionally out of scope).
- Only one local CORS policy is configured for local frontend hosts.
- The frontend uses one-page stateful flow without route-based navigation.
- The current test suite is backend-focused; frontend unit tests are not included in this phase plan.

## Requirement Traceability

| Requirement                                                   | Implementation Location                                                     | Test Coverage Location                                                                          |
| ------------------------------------------------------------- | --------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------- |
| Backend is .NET 8+ Minimal API                                | HotelStay.Api.csproj, Program endpoints and DI                              | SearchEndpointTests, ReservationEndpointTests                                                   |
| Frontend is React + TypeScript (Vite)                         | hotel-stay-ui package.json, src/App.tsx, src/index.css                      | Manual E2E verification in Phase 5                                                              |
| xUnit meaningful business coverage                            | HotelStay.Tests integration suite                                           | dotnet test HotelStay.Tests                                                                     |
| Fully offline deterministic stubs                             | PremierStaysProvider, BudgetNestsProvider, InMemoryReservationStore         | Search_IsDeterministic_ForSameInputs, Reserve_ReferencesAreDeterministicAndIncrementPerProvider |
| Provider architecture with IHotelProvider and DI              | Providers/IHotelProvider.cs, Program service registration                   | Search_ProviderNormalization_IsCorrectForPremierAndBudget                                       |
| No real APIs, no secrets, no auth, no DB                      | Providers use static in-memory records, no auth middleware, in-memory store | Integration tests run against local in-process TestServer                                       |
| GET /hotels/search endpoint exists                            | Program MapGet /hotels/search                                               | SearchEndpointTests                                                                             |
| POST /hotels/reserve endpoint exists                          | Program MapPost /hotels/reserve                                             | ReservationEndpointTests                                                                        |
| GET /hotels/reservation/{reference} endpoint exists           | Program MapGet /hotels/reservation/{reference}                              | Reserve_CreatedReservation_CanBeFetchedByReference                                              |
| Search queries both providers                                 | Program uses IEnumerable<IHotelProvider> and Task.WhenAll                   | Search_ProviderNormalization_IsCorrectForPremierAndBudget                                       |
| Normalize PremierStays PascalCase and BudgetNests snake_case  | PremierStaysProvider and BudgetNestsProvider mapping logic                  | Search_ProviderNormalization_IsCorrectForPremierAndBudget                                       |
| Filter BudgetNests available=false                            | Program offer filter and BudgetNests IsAvailable mapping                    | Search_FiltersUnavailableBudgetNestsRecords                                                     |
| Return 400 when destination/checkIn/checkOut missing          | Program search validation guards and ErrorFactory.Validation                | Search_MissingDestination_Returns400                                                            |
| Return 400 when checkOut is not after checkIn                 | Program search/reserve date validation                                      | Search_CheckOutNotAfterCheckIn_Returns400                                                       |
| roomType optional in search                                   | Program optional roomType parse and filter                                  | Search_OptionalRoomTypeFilter_IsApplied                                                         |
| PremierStays always available with detailed fields            | PremierStaysProvider static records and rich mapping                        | Search_ProviderNormalization_IsCorrectForPremierAndBudget                                       |
| BudgetNests minimal detail and may be unavailable             | BudgetNestsProvider static records and IsAvailable flag                     | Search_FiltersUnavailableBudgetNestsRecords                                                     |
| Both providers support Standard/Deluxe/Suite                  | Domain RoomType enum and provider room mapping                              | Search_ProviderNormalization_IsCorrectForPremierAndBudget                                       |
| Per-night and total-stay prices shown by API and UI           | Program totalStayPrice calculation and App table/confirmation rendering     | Search_TotalPrice_IsPerNightTimesNights                                                         |
| Cancellation mapping rules implemented                        | PremierStaysProvider and BudgetNestsProvider cancellation policy mapping    | Search_ProviderNormalization_IsCorrectForPremierAndBudget                                       |
| International requires Passport; domestic accepts National ID | CityDocumentRules and reserve validation in Program                         | Reserve_DocumentValidationMatrix_IsEnforced                                                     |
| At least 2 domestic and 3 international cities defined        | CityDocumentRules fixed city sets                                           | Reserve_DocumentValidationMatrix_IsEnforced                                                     |
| Server returns 422 with clear mismatch message                | Program Results.Json(..., 422) and ErrorFactory.DocumentMismatch            | Reserve_DocumentValidationMatrix_IsEnforced                                                     |
| README, spec.md, prompts.md, reflection.md artifacts          | Root documentation files                                                    | N/A                                                                                             |
| Search form fields in UI                                      | App.tsx search form controls                                                | Manual E2E verification in Phase 5                                                              |
| Results include provider, room, per-night, total, policy      | App.tsx results table                                                       | Manual E2E verification in Phase 5                                                              |
| Sort by total price                                           | App.tsx sortOrder and sortedResults                                         | Manual E2E verification in Phase 5                                                              |
| Reservation form fields in UI                                 | App.tsx guest/document form                                                 | Manual E2E verification in Phase 5                                                              |
| Confirmation includes reference/provider/total/policy         | App.tsx confirmation card                                                   | Manual E2E verification in Phase 5                                                              |
| Empty and error states in UI                                  | App.tsx notice blocks for empty/loading/error/validation                    | Manual E2E verification in Phase 5                                                              |
