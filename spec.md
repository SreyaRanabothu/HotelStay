# Hotel Stay Availability - Technical Specification

## 1. Goal

Build an offline, deterministic Hotel Stay Availability application with:

- Backend: .NET 8 Minimal API
- Frontend: React + Vite + TypeScript
- Tests: xUnit with business-logic coverage

The system aggregates hotel availability from two stub providers, normalizes their responses, supports reservation creation, and reservation lookup.

## 2. Scope and Constraints

In scope:

- Search availability by destination/date/optional room type
- Reserve one selected offer
- Fetch reservation by reference
- Deterministic, offline provider behavior
- Client-side and server-side document validation

Out of scope:

- Real external APIs
- Auth/identity
- Database/persistent storage
- Secrets/credentials

## 3. High-Level Architecture

Monorepo structure:

- `backend/HotelStay.Api` - .NET 8 Minimal API
- `backend/HotelStay.Domain` - domain models, enums, interfaces, business rules
- `backend/HotelStay.Infrastructure` - deterministic stub providers and adapters
- `backend/HotelStay.Tests` - xUnit tests (validation, normalization, pricing, reservation flow)
- `frontend/` - React + TypeScript app (Vite)

Dependency flow:

- API depends on Domain + Infrastructure
- Infrastructure depends on Domain
- Tests can reference API/domain/infrastructure as needed

DI registration:

- `IHotelProvider` implemented by `PremierStaysProvider` and `BudgetNestsProvider`
- `IReservationService`, `IDocumentValidationService`, `IPriceCalculator` registered as scoped/singleton per stateless behavior

## 4. Domain Model

### 4.1 Enums

- `RoomType`: `Standard`, `Deluxe`, `Suite`
- `DocumentType`: `Passport`, `NationalId`
- `CancellationPolicyType`: `FreeCancellation`, `Flexible`, `NonRefundable`

### 4.2 Core Models

- `HotelSearchRequest`
  - `string Destination`
  - `DateOnly CheckIn`
  - `DateOnly CheckOut`
  - `RoomType? RoomType`
- `HotelOffer`
  - `string OfferId`
  - `string Provider` (`PremierStays` or `BudgetNests`)
  - `string HotelName`
  - `string Destination`
  - `RoomType RoomType`
  - `decimal PerNightRate`
  - `decimal TotalStayPrice`
  - `CancellationPolicy CancellationPolicy`
  - `int? StarRating` (nullable for BudgetNests)
  - `string[] Amenities` (may be empty)
- `CancellationPolicy`
  - `CancellationPolicyType Type`
  - `string Description`
- `ReservationRequest`
  - `string OfferId`
  - `string Provider`
  - `string Destination`
  - `DateOnly CheckIn`
  - `DateOnly CheckOut`
  - `string GuestName`
  - `DocumentType DocumentType`
  - `string DocumentNumber`
- `Reservation`
  - `string Reference`
  - `string Provider`
  - `string OfferId`
  - `string GuestName`
  - `string Destination`
  - `DateOnly CheckIn`
  - `DateOnly CheckOut`
  - `RoomType RoomType`
  - `decimal PerNightRate`
  - `decimal TotalStayPrice`
  - `CancellationPolicy CancellationPolicy`
  - `DateTimeOffset CreatedAtUtc`

## 5. Provider Contracts

### 5.1 Unified Provider Interface

```csharp
public interface IHotelProvider
{
    string Name { get; }

    Task<IReadOnlyList<HotelOffer>> SearchAsync(HotelSearchRequest request, CancellationToken cancellationToken);

    Task<Reservation?> GetReservationAsync(string reference, CancellationToken cancellationToken);

    Task<Reservation> ReserveAsync(ReservationRequest request, CancellationToken cancellationToken);
}
```

### 5.2 Source Payload Shapes (deterministic stubs)

PremierStays (PascalCase JSON):

```json
{
  "HotelId": "PS-100",
  "HotelName": "Premier Downtown",
  "Destination": "Paris",
  "RoomType": "Deluxe",
  "PerNightRate": 180.0,
  "FreeCancellation": true,
  "StarRating": 5,
  "Amenities": ["WiFi", "Breakfast", "Gym"]
}
```

Mapping rules:

- `FreeCancellation=true` -> `FreeCancellation up to 48h before check-in`
- `FreeCancellation=false` -> `NonRefundable`

BudgetNests (snake_case JSON):

```json
{
  "hotel_id": "BN-200",
  "hotel_name": "Budget Central",
  "destination": "Paris",
  "room_type": "standard",
  "per_night_rate": 79.0,
  "available": true,
  "cancellation": "flexible"
}
```

Mapping rules:

- `available=false` records are filtered out
- `cancellation=flexible` -> `Flexible up to 24h before check-in`
- `cancellation=non_refundable` -> `NonRefundable`

Room type normalization:

- PremierStays values: `Standard|Deluxe|Suite`
- BudgetNests values: `standard|deluxe|suite`
- Map all to unified enum `RoomType`

### 5.3 Normalization Mapping Table (Provider -> Unified DTO)

| Unified Field                    | PremierStays Source (PascalCase) | BudgetNests Source (snake_case) | Mapping Rule                                                                                                                                 |
| -------------------------------- | -------------------------------- | ------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------- | ---- | ---------- | --------- | ----------- |
| `offerId`                        | `HotelId`, `RoomType`, dates     | `hotel_id`, `room_type`, dates  | Deterministic composition: `{provider}                                                                                                       | {id} | {roomType} | {checkIn} | {checkOut}` |
| `provider`                       | constant                         | constant                        | `PremierStays` or `BudgetNests`                                                                                                              |
| `hotelName`                      | `HotelName`                      | `hotel_name`                    | Direct mapping                                                                                                                               |
| `destination`                    | `Destination`                    | `destination`                   | Direct mapping                                                                                                                               |
| `roomType`                       | `RoomType`                       | `room_type`                     | Normalize to enum `RoomType` (case-insensitive)                                                                                              |
| `perNightRate`                   | `PerNightRate`                   | `per_night_rate`                | Direct decimal mapping                                                                                                                       |
| `totalStayPrice`                 | computed                         | computed                        | `perNightRate * (checkOut - checkIn in nights)`                                                                                              |
| `cancellationPolicy.type`        | `FreeCancellation` bool          | `cancellation` string           | Premier: true->`FreeCancellation`, false->`NonRefundable`; Budget: `flexible`->`Flexible`, `non_refundable`->`NonRefundable`                 |
| `cancellationPolicy.description` | `FreeCancellation` bool          | `cancellation` string           | Premier: "Free cancellation up to 48h before check-in" or "Non-refundable"; Budget: "Flexible up to 24h before check-in" or "Non-refundable" |
| `starRating`                     | `StarRating`                     | n/a                             | Premier only; Budget null                                                                                                                    |
| `amenities`                      | `Amenities`                      | n/a                             | Premier list; Budget empty array                                                                                                             |
| availability gate                | implicit always available        | `available`                     | Exclude Budget rows where `available=false`                                                                                                  |

## 6. Validation Rules

### 6.1 Search Validation

Return `400 Bad Request` when:

- Any of `destination`, `checkIn`, `checkOut` missing
- `checkOut <= checkIn`

`roomType` is optional.

### 6.2 Document Validation (search-independent, reservation phase)

City sets (deterministic constants):

- Domestic: `London`, `Manchester`
- International: `Paris`, `Tokyo`, `New York`

Rules:

- International destination -> `Passport` required
- Domestic destination -> `NationalId` accepted (and considered valid)
- On mismatch return `422 Unprocessable Entity` with clear message

### 6.3 City Classification Table

| City       | Classification |
| ---------- | -------------- |
| London     | Domestic       |
| Manchester | Domestic       |
| Paris      | International  |
| Tokyo      | International  |
| New York   | International  |

### 6.4 Document Validation Decision Table

| City Type     | DocumentType = Passport | DocumentType = NationalId |
| ------------- | ----------------------- | ------------------------- |
| Domestic      | Accept (valid)          | Accept (valid)            |
| International | Accept (valid)          | Reject with `422`         |

## 7. API Contracts

### 7.1 GET /hotels/search

Query params:

- `destination` (required)
- `checkIn` (required, yyyy-MM-dd)
- `checkOut` (required, yyyy-MM-dd)
- `roomType` (optional)

Behavior:

- Validate inputs
- Query both providers
- Merge normalized offers
- Filter out BudgetNests unavailable records
- Compute and return both per-night and total-stay prices

Response 200:

```json
[
  {
    "offerId": "PS-100|Deluxe|2026-07-10|2026-07-12",
    "provider": "PremierStays",
    "hotelName": "Premier Downtown",
    "destination": "Paris",
    "roomType": "Deluxe",
    "perNightRate": 180.0,
    "totalStayPrice": 360.0,
    "cancellationPolicy": {
      "type": "FreeCancellation",
      "description": "Free cancellation up to 48h before check-in"
    },
    "starRating": 5,
    "amenities": ["WiFi", "Breakfast", "Gym"]
  }
]
```

Response 400 example:

```json
{
  "message": "checkOut must be after checkIn"
}
```

Status codes:

- `200` success
- `400` request validation failed

### 7.2 POST /hotels/reserve

Request:

```json
{
  "offerId": "PS-100|Deluxe|2026-07-10|2026-07-12",
  "provider": "PremierStays",
  "destination": "Paris",
  "checkIn": "2026-07-10",
  "checkOut": "2026-07-12",
  "guestName": "Alex Carter",
  "documentType": "Passport",
  "documentNumber": "P1234567"
}
```

Behavior:

- Validate reservation input
- Validate destination/document rules
- Reserve via selected provider

Response 201:

```json
{
  "reference": "R-PREMIERSTAYS-000001",
  "provider": "PremierStays",
  "offerId": "PS-100|Deluxe|2026-07-10|2026-07-12",
  "guestName": "Alex Carter",
  "destination": "Paris",
  "checkIn": "2026-07-10",
  "checkOut": "2026-07-12",
  "roomType": "Deluxe",
  "perNightRate": 180.0,
  "totalStayPrice": 360.0,
  "cancellationPolicy": {
    "type": "FreeCancellation",
    "description": "Free cancellation up to 48h before check-in"
  }
}
```

Response 422 example:

```json
{
  "message": "Passport is required for international destination Paris"
}
```

Status codes:

- `201` created
- `400` request validation failed
- `422` document mismatch

### 7.3 GET /hotels/reservation/{reference}

Behavior:

- Lookup by reference across providers
- Return first match
- 404 if not found

Response 200: reservation payload above.

Status codes:

- `200` found
- `404` not found

## 8. Error Payload Structure

Standard error body:

```json
{
  "code": "VALIDATION_ERROR",
  "message": "checkOut must be after checkIn",
  "details": [
    {
      "field": "checkOut",
      "issue": "must be after checkIn"
    }
  ]
}
```

Field semantics:

- `code`: stable machine-friendly error key
- `message`: concise human-readable summary
- `details`: optional list of field-level diagnostics

Examples:

- `400` missing destination

```json
{
  "code": "VALIDATION_ERROR",
  "message": "destination is required",
  "details": [
    {
      "field": "destination",
      "issue": "required"
    }
  ]
}
```

- `422` document mismatch

```json
{
  "code": "DOCUMENT_TYPE_MISMATCH",
  "message": "Passport is required for international destination Paris",
  "details": [
    {
      "field": "documentType",
      "issue": "Passport required for destination category International"
    }
  ]
}
```

## 9. Deterministic Scenarios by Provider

| Scenario ID | Provider     | Destination | RoomType | Availability | PerNightRate | Cancellation Source      | Expected Unified Cancellation |
| ----------- | ------------ | ----------- | -------- | ------------ | -----------: | ------------------------ | ----------------------------- |
| PS-1        | PremierStays | Paris       | Deluxe   | true         |       180.00 | `FreeCancellation=true`  | FreeCancellation (48h)        |
| PS-2        | PremierStays | London      | Standard | true         |       140.00 | `FreeCancellation=false` | NonRefundable                 |
| BN-1        | BudgetNests  | Paris       | standard | true         |        79.00 | `flexible`               | Flexible (24h)                |
| BN-2        | BudgetNests  | Manchester  | deluxe   | false        |        69.00 | `non_refundable`         | Excluded due to unavailable   |
| BN-3        | BudgetNests  | New York    | suite    | true         |       120.00 | `non_refundable`         | NonRefundable                 |

## 10. Determinism Strategy

- Provider search data is static in-memory fixtures
- No random values in pricing or availability
- Reservation reference generated from deterministic per-provider incrementing counter pattern:
  - `R-PREMIERSTAYS-000001`, `R-BUDGETNESTS-000001`, etc.
- Data lifetime is process-memory only (no persistence)

## 11. Frontend Functional Spec

Screens/components:

- Search form:
  - Destination (select from known cities)
  - Check-in date
  - Check-out date
  - Optional room type selector
- Results list/table:
  - Provider badge
  - Room type
  - Per-night rate
  - Total stay price
  - Cancellation policy
  - Sort by total price (asc/desc toggle)
- Reservation form:
  - Guest name
  - Document type
  - Document number
- Confirmation panel:
  - Reference
  - Provider
  - Total price
  - Cancellation policy

UI states:

- Empty state when no results
- Error state for validation/server errors
- Client-side validation mirrors server document rules

## 12. Testing Strategy (xUnit)

Must include meaningful business logic tests:

- Search validation:
  - Missing required params -> 400
  - `checkOut <= checkIn` -> 400
- Normalization and filtering:
  - PremierStays PascalCase payload maps correctly
  - BudgetNests snake_case payload maps correctly
  - BudgetNests `available=false` excluded
- Pricing:
  - `totalStayPrice = perNightRate * numberOfNights`
- Cancellation mapping:
  - PremierStays free/non-refundable mapping
  - BudgetNests flexible/non-refundable mapping
- Document validation:
  - International + NationalId -> 422
  - International + Passport -> pass
  - Domestic + NationalId -> pass
- Reservation retrieval:
  - Reserve then fetch by reference works
  - Unknown reference -> 404

## 13. Non-Functional Considerations

- Offline runnable end-to-end
- Deterministic outputs
- Clear, consistent API errors
- Simple layering and DI for extensibility

## 14. Deliverables

Repository files to include:

- `spec.md` (this document, created before implementation)
- `README.md`
- `prompts.md`
- `reflection.md`
- Backend, frontend, and test projects

## 15. Assumptions

- Domestic vs international classification is based on fixed city set only
- Same currency across providers (displayed as plain numeric value)
- Reservation request includes selected `provider` and `offerId` from search results
- In-memory reservation store is acceptable and reset on process restart

## 16. Non-Goals

- Integrating real hotel supplier APIs
- Authentication/authorization and user accounts
- Persistent storage, migrations, or reporting database
- Payment processing
- Multi-currency conversion or exchange-rate handling
