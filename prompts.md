# Prompts Log

## Significant Prompts Used

1. Master guardrails prompt defining hard requirements, architecture constraints, and phased workflow.
2. Phase 1 analysis and design prompt requiring architecture, contracts, validation, and extension strategy.
3. Phase 2 spec prompt requiring complete model/interface/contract documentation in spec.md before coding.
4. Phase 3 scaffold prompt requiring .NET 8 Minimal API, React TypeScript Vite, and xUnit project wiring.
5. Phase 4 backend implementation prompt requiring IHotelProvider, deterministic providers, endpoints, and error contracts.
6. Phase 5 frontend implementation prompt requiring search/results/reserve/confirmation flows and validation states.
7. Phase 6 test prompt requiring meaningful xUnit coverage for endpoint and business logic behavior.
8. Phase 7 docs prompt requiring setup docs, assumptions, and requirement traceability.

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
