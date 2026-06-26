# Prompts Log

## Significant Prompts Used

Tool - Github Copilot  
Model - Claude Haiku 4.5

1. Master guardrails prompt defining hard requirements, architecture constraints, and phased workflow.
2. Phase 1 analysis and design prompt requiring architecture, contracts, validation, and extension strategy.
3. Phase 2 spec prompt requiring complete model/interface/contract documentation in spec.md before coding.
4. Phase 3 scaffold prompt requiring .NET 8 Minimal API, React TypeScript Vite, and xUnit project wiring.
5. Phase 4 backend implementation prompt requiring IHotelProvider, deterministic providers, endpoints, and error contracts.
6. Phase 5 frontend implementation prompt requiring search/results/reserve/confirmation flows and validation states.
7. Phase 6 test prompt requiring meaningful xUnit coverage for endpoint and business logic behavior.
8. Phase 7 docs prompt requiring setup docs, assumptions, and requirement traceability.

PROMPT 1 - Master Guardrails 

You are the lead solution engineer for a coding challenge. Build an end-to-end, runnable Hotel Stay Availability application from scratch in this workspace.

Hard requirements (must all pass):
- Backend: .NET 8+ Minimal API in C#
- Frontend: React (prefer Vite + TypeScript)
- Tests: xUnit with meaningful business-logic coverage
- Fully offline; deterministic stub providers; no real external APIs
- Provider architecture must use IHotelProvider and DI
- Scope constraints: no real hotel APIs, no credentials/secrets, no auth, no persistence/database
- Submission format: publish as a public GitHub repository only (no zip submission)
- API endpoints:
  - GET /hotels/search?destination={city}&checkIn={date}&checkOut={date}&roomType={type}
  - POST /hotels/reserve
  - GET /hotels/reservation/{reference}
- Search endpoint behavior:
  - Query both providers
  - Normalize responses from:
    - PremierStays (PascalCase JSON)
    - BudgetNests (snake_case JSON)
  - Filter BudgetNests records where available=false
  - Return 400 if destination/checkIn/checkOut is missing
  - Return 400 if checkOut is not after checkIn
  - roomType is optional
- Providers:
  - PremierStays: always available; full detail (rate, cancellation policy, amenities, star rating)
  - BudgetNests: minimal detail; may be unavailable; rate + policy only
  - Both support Standard, Deluxe, Suite (map to unified enum)
  - Both return per-night rates; API and UI must show per-night and total-stay prices
- Cancellation mapping:
  - PremierStays: FreeCancellation up to 48h before check-in OR NonRefundable
  - BudgetNests: Flexible up to 24h before check-in OR NonRefundable
- Document validation:
  - International destination -> Passport required
  - Domestic destination -> National ID accepted
  - Define at least 2 domestic and 3 international cities
  - Validate both client-side (React) and server-side (.NET)
  - Return 422 with clear message when mismatch
- Submission artifacts:
  - README.md (setup/run/test instructions and assumptions)
  - spec.md (models/interfaces/contracts) committed before implementation files
  - prompts.md (significant AI prompts + key judgment notes)
  - reflection.md (what to improve with more time)
- Frontend UX requirements:
  - Search form: destination, check-in, check-out, optional room type
  - Results include provider badge, room type, per-night rate, total price, cancellation policy
  - Sortable by total price
  - Reservation form with guest name, document type, document number
  - Confirmation with reference, provider, total price, cancellation policy
  - Include empty state and error state

Execution rules:
- Work phase-by-phase and stop after each phase with a checklist.
- First produce and finalize spec.md before writing implementation code.
- After implementation, run tests and provide requirement-by-requirement compliance table.
- If any requirement fails, fix it before declaring done.

----------------------------------------------------------------
PROMPT 2 - Analysis and Design (no code yet)
----------------------------------------------------------------
Phase 1 only. Do not generate implementation code yet.

Produce:
- Architecture overview for:
  - HotelStay.Api (Minimal API)
  - hotel-stay-ui (React + TypeScript)
  - HotelStay.Tests (xUnit)
- Domain model and unified enums
- Provider-specific input/output contract assumptions
- Normalization strategy from provider models -> unified API DTOs
- Date validation strategy and error response contract
- Reservation reference generation strategy
- Deterministic stub scenario matrix
- Test strategy map linked to each requirement
- Extension plan for adding a third provider without changing core flow

Then output a concrete file/folder plan.
Stop and wait for approval.

----------------------------------------------------------------
PROMPT 3 - spec.md first (must be complete)
----------------------------------------------------------------
Phase 2 only. Create spec.md now, no implementation code.

spec.md must include:
- Unified data models and enums
- IHotelProvider interface contract
- Provider DTO examples:
  - PremierStays PascalCase sample JSON
  - BudgetNests snake_case sample JSON
- Normalization mapping table per field
- Domestic/international city table (>=2 domestic, >=3 international)
- Document validation decision table (city type x document type)
- Endpoint contracts with request/response and status codes (200, 400, 422, etc.)
- Error payload structure and examples
- Deterministic scenarios for each provider
- Assumptions and non-goals

After creating spec.md, print a checklist proving all above sections exist.
Stop and wait for approval before any implementation files are created.

----------------------------------------------------------------
PROMPT 4 - Scaffold solution (React + .NET + xUnit)
----------------------------------------------------------------
Phase 3. Scaffold full solution structure exactly:
- /README.md
- /spec.md
- /prompts.md
- /reflection.md
- /HotelStay.Api
- /HotelStay.Tests
- /hotel-stay-ui

Technical choices:
- .NET 8 Minimal API
- React + Vite + TypeScript
- xUnit test project

Implement project wiring and baseline build scripts so backend, frontend, and tests run locally offline.
Then stop and show run commands.

----------------------------------------------------------------
PROMPT 5 - Backend implementation (Minimal API)
----------------------------------------------------------------
Phase 4. Implement backend end-to-end.

Required implementation details:
- IHotelProvider abstraction
- Two DI-injected providers: PremierStaysProvider and BudgetNestsProvider
- Deterministic stub data with representative scenarios
- Search endpoint:
  - Validate required params and date order
  - Query both providers
  - Normalize to unified DTO
  - Filter unavailable BudgetNests records
  - Apply optional roomType filter
  - Compute total stay using nights * per-night rate
- Reserve endpoint:
  - Validate destination-document compatibility server-side
  - Return 422 with clear message on mismatch
  - Return reservation reference and confirmation details
- Reservation lookup endpoint by reference
- In-memory reservation store (runtime only)
- Consistent error payloads for 400 and 422

After coding:
- Build solution
- Run tests
- Fix all failing compile/test issues
- Summarize implemented files and endpoint examples

----------------------------------------------------------------
PROMPT 6 - React frontend implementation
----------------------------------------------------------------
Phase 5. Implement React UI end-to-end and integrate with backend.

Screens/flows required:
- Search form:
  - destination
  - check-in
  - check-out
  - optional room type
- Results list/table:
  - provider badge
  - room type
  - per-night rate
  - total price
  - cancellation policy
  - sort by total price (asc/desc)
- Reserve action from selected room
- Reservation form:
  - guest name
  - document type
  - document number
- Client-side document validation matching server rules
- Confirmation page/section:
  - reference number
  - provider
  - total price
  - cancellation policy
- UI states:
  - loading
  - empty results
  - API error
  - validation errors

Constraints:
- Mobile-friendly responsive UI
- Clear error messages
- No external paid services or credentials

After coding, run app and verify end-to-end flow manually.

----------------------------------------------------------------
PROMPT 7 - xUnit tests with meaningful coverage
----------------------------------------------------------------
Phase 6. Implement meaningful xUnit tests (not cosmetic).

Must cover:
- Missing required search params -> 400
- checkOut <= checkIn -> 400
- Provider normalization correctness (PascalCase and snake_case)
- Filtering unavailable BudgetNests entries
- Optional roomType filter behavior
- Total price calculation from per-night * nights
- Document validation matrix (domestic/international vs Passport/National ID)
- 422 mismatch message quality
- Reservation creation and retrieval by reference

Also include:
- Tests for deterministic provider behavior
- Focus on business logic and endpoint contract behavior

Run full test suite and present concise pass/fail report.

----------------------------------------------------------------
PROMPT 8 - Docs and traceability completion
----------------------------------------------------------------
Phase 7. Complete submission-grade docs.

Create/update:
- README.md:
  - prerequisites
  - clean clone setup
  - backend run steps
  - frontend run steps
  - test run steps
  - assumptions and known limitations
- prompts.md:
  - significant prompts used
  - key judgment decisions and why
- reflection.md:
  - what to improve with more time

Add a requirement traceability table mapping:
- each challenge requirement
- implementation location (file/class/endpoint)
- test coverage location

----------------------------------------------------------------
PROMPT 9 - Final compliance gate (strict)
----------------------------------------------------------------
Final gate. Audit every requirement and definition-of-done item.

Output:
- Pass/fail checklist for each requirement
- Any gaps found
- Exact fixes applied for each gap
- Final commands for backend, frontend, and tests from clean clone

Do not declare complete until all items are passing.
 
-------------------------------------------------------------------



## Key Judgment Decisions and Why

### 1) Keep provider architecture in API project for challenge speed

Decision:

- Implemented providers, domain models, and services inside HotelStay.Api folders instead of splitting into multiple compiled class library projects.

Why:

- Preserves clean structure while reducing project-management overhead for a coding challenge timeline.

### 2) Deterministic in-memory reservation references

Decision:

- Used provider-specific incrementing counters in InMemoryReservationStore with reference format R-PROVIDER-000001.

Why:

- Satisfies deterministic behavior and avoids random IDs or persistence.

### 3) Normalize provider differences in provider classes, aggregate in endpoint

Decision:

- Each provider maps its native payload shape to unified HotelOffer.
- Endpoint aggregates all providers and applies shared filtering and price calculation.

Why:

- Keeps per-provider concerns localized and common orchestration centralized.

### 4) Explicit structured error payloads for 400 and 422

Decision:

- Standardized errors with code, message, details.

Why:

- Improves frontend handling, testability, and requirement clarity.

### 5) City rules implemented as fixed deterministic sets

Decision:

- Domestic: London, Manchester.
- International: Paris, Tokyo, New York.

Why:

- Directly follows challenge constraints and enables deterministic client/server validation.

### 6) Frontend validation mirrors backend rules before submission

Decision:

- Implemented client-side date and document checks in App flow before API calls.

Why:

- Better UX with immediate feedback and compliance with dual-side validation requirement.

### 7) CORS adjustment for localhost and 127.0.0.1

Decision:

- Added both origins to local CORS policy.

Why:

- Manual browser test used 127.0.0.1 frontend while API origin policy initially allowed only localhost.

### 8) Integration tests over unit-only tests

Decision:

- Focused on API integration tests via WebApplicationFactory to validate contracts and business behavior end-to-end.

Why:

- Gives higher confidence against challenge acceptance criteria than isolated unit tests alone.
