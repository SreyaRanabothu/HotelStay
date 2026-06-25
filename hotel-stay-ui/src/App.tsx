import { useMemo, useState } from 'react'
import type { FormEvent } from 'react'

type RoomType = 'Standard' | 'Deluxe' | 'Suite'
type DocumentType = 'Passport' | 'NationalId'

type SearchResult = {
  offerId: string
  provider: string
  hotelName: string
  destination: string
  roomType: RoomType
  perNightRate: number
  totalStayPrice: number
  cancellationPolicy: {
    type: string
    description: string
  }
  starRating: number | null
  amenities: string[]
}

type ReservationConfirmation = {
  reference: string
  provider: string
  offerId: string
  guestName: string
  destination: string
  checkIn: string
  checkOut: string
  roomType: RoomType
  perNightRate: number
  totalStayPrice: number
  cancellationPolicy: {
    type: string
    description: string
  }
}

type ApiError = {
  code: string
  message: string
  details?: Array<{ field: string; issue: string }>
}

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5070'

const cityOptions = ['Hyderabad', 'Delhi', 'Paris', 'Tokyo', 'New York'] as const
const roomOptions: RoomType[] = ['Standard', 'Deluxe', 'Suite']

const domesticCities = new Set(['Hyderabad', 'Delhi'])
const internationalCities = new Set(['Paris', 'Tokyo', 'New York'])

function isDocumentValid(destination: string, documentType: DocumentType): { valid: boolean; message?: string } {
  if (internationalCities.has(destination) && documentType !== 'Passport') {
    return {
      valid: false,
      message: `Passport is required for international destination ${destination}`,
    }
  }

  if (!domesticCities.has(destination) && !internationalCities.has(destination)) {
    return {
      valid: false,
      message: `Unknown destination '${destination}'.`,
    }
  }

  return { valid: true }
}

function formatMoney(value: number): string {
  return `$${value.toFixed(2)}`
}

function App() {
  const [destination, setDestination] = useState<string>('')
  const [checkIn, setCheckIn] = useState<string>('')
  const [checkOut, setCheckOut] = useState<string>('')
  const [roomType, setRoomType] = useState<string>('')
  const [sortOrder, setSortOrder] = useState<'asc' | 'desc'>('asc')

  const [results, setResults] = useState<SearchResult[]>([])
  const [selectedOffer, setSelectedOffer] = useState<SearchResult | null>(null)
  const [confirmation, setConfirmation] = useState<ReservationConfirmation | null>(null)

  const [guestName, setGuestName] = useState<string>('')
  const [documentType, setDocumentType] = useState<DocumentType>('Passport')
  const [documentNumber, setDocumentNumber] = useState<string>('')

  const [loading, setLoading] = useState<boolean>(false)
  const [errorMessage, setErrorMessage] = useState<string>('')
  const [validationMessage, setValidationMessage] = useState<string>('')

  const sortedResults = useMemo(() => {
    return [...results].sort((a, b) => {
      if (sortOrder === 'asc') {
        return a.totalStayPrice - b.totalStayPrice
      }

      return b.totalStayPrice - a.totalStayPrice
    })
  }, [results, sortOrder])

  async function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setErrorMessage('')
    setValidationMessage('')
    setConfirmation(null)
    setSelectedOffer(null)
    setResults([])

    if (!destination || !checkIn || !checkOut) {
      setValidationMessage('Destination, check-in, and check-out are required.')
      return
    }

    if (checkOut <= checkIn) {
      setValidationMessage('Check-out must be after check-in.')
      return
    }

    setLoading(true)
    try {
      const params = new URLSearchParams({ destination, checkIn, checkOut })
      if (roomType) {
        params.set('roomType', roomType)
      }

      const response = await fetch(`${API_BASE}/hotels/search?${params.toString()}`)
      const payload = (await response.json()) as SearchResult[] | ApiError

      if (!response.ok) {
        setResults([])
        setErrorMessage((payload as ApiError).message ?? 'Search failed.')
        return
      }

      setResults(payload as SearchResult[])
    } catch {
      setErrorMessage('Could not reach backend API. Ensure backend is running on localhost.')
      setResults([])
    } finally {
      setLoading(false)
    }
  }

  async function handleReserve(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setErrorMessage('')
    setValidationMessage('')

    if (!selectedOffer) {
      setValidationMessage('Select an offer before reserving.')
      return
    }

    if (!guestName.trim() || !documentNumber.trim()) {
      setValidationMessage('Guest name and document number are required.')
      return
    }

    const validation = isDocumentValid(selectedOffer.destination, documentType)
    if (!validation.valid) {
      setValidationMessage(validation.message ?? 'Document validation failed.')
      return
    }

    setLoading(true)
    try {
      const response = await fetch(`${API_BASE}/hotels/reserve`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          offerId: selectedOffer.offerId,
          provider: selectedOffer.provider,
          destination: selectedOffer.destination,
          checkIn,
          checkOut,
          guestName: guestName.trim(),
          documentType,
          documentNumber: documentNumber.trim(),
        }),
      })

      const payload = (await response.json()) as ReservationConfirmation | ApiError
      if (!response.ok) {
        setErrorMessage((payload as ApiError).message ?? 'Reservation failed.')
        return
      }

      setConfirmation(payload as ReservationConfirmation)
    } catch {
      setErrorMessage('Could not submit reservation. Check backend connectivity.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="app-shell">
      <header className="masthead">
        <p className="eyebrow">Offline Booking Challenge</p>
        <h1>Hotel Stay Availability</h1>
        <p className="subtitle">Compare deterministic provider offers and reserve in one flow.</p>
      </header>

      <section className="card">
        <h2>Search Hotels</h2>
        <form className="grid-form" onSubmit={handleSearch}>
          <label>
            Destination
            <select value={destination} onChange={(e) => setDestination(e.target.value)}>
              <option value="">-- Select a destination --</option>
              {cityOptions.map((city) => (
                <option key={city} value={city}>
                  {city}
                </option>
              ))}
            </select>
          </label>

          <label>
            Check-in
            <input type="date" value={checkIn} onChange={(e) => setCheckIn(e.target.value)} />
          </label>

          <label>
            Check-out
            <input type="date" value={checkOut} onChange={(e) => setCheckOut(e.target.value)} />
          </label>

          <label>
            Room type (optional)
            <select value={roomType} onChange={(e) => setRoomType(e.target.value)}>
              <option value="">Any</option>
              {roomOptions.map((room) => (
                <option key={room} value={room}>
                  {room}
                </option>
              ))}
            </select>
          </label>

          <div className="actions-row">
            <button type="submit" disabled={loading}>
              {loading ? 'Searching...' : 'Search'}
            </button>
          </div>
        </form>
      </section>

      {!selectedOffer && !confirmation && (
        <section className="card">
          <div className="results-head">
            <h2>Results</h2>
            <button type="button" className="ghost" onClick={() => setSortOrder(sortOrder === 'asc' ? 'desc' : 'asc')}>
              Sort total: {sortOrder === 'asc' ? 'Low to High' : 'High to Low'}
            </button>
          </div>

          {validationMessage && <p className="notice warning">{validationMessage}</p>}
          {errorMessage && <p className="notice error">{errorMessage}</p>}

          {!loading && results.length === 0 && !errorMessage && <p className="notice">No hotels yet. Run a search to begin.</p>}

          {loading && <p className="notice">Loading offers...</p>}

          {!loading && results.length > 0 && (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Provider</th>
                    <th>Hotel</th>
                    <th>Room</th>
                    <th>Per-night</th>
                    <th>Total</th>
                    <th>Cancellation</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  {sortedResults.map((offer) => (
                    <tr key={offer.offerId}>
                      <td>
                        <span className={`badge ${offer.provider === 'PremierStays' ? 'premier' : 'budget'}`}>{offer.provider}</span>
                      </td>
                      <td>{offer.hotelName}</td>
                      <td>{offer.roomType}</td>
                      <td>{formatMoney(offer.perNightRate)}</td>
                      <td>{formatMoney(offer.totalStayPrice)}</td>
                      <td>{offer.cancellationPolicy.description}</td>
                      <td>
                        <button
                          type="button"
                          onClick={() => {
                            setSelectedOffer(offer)
                            setConfirmation(null)
                          }}
                        >
                          Reserve
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      )}

      {selectedOffer && !confirmation && (
        <section className="card">
          <h2>Reservation Details</h2>
          <p className="selected-offer">
            Selected: <strong>{selectedOffer.hotelName}</strong> ({selectedOffer.provider}) - {formatMoney(selectedOffer.totalStayPrice)}
          </p>
          {validationMessage && <p className="notice warning">{validationMessage}</p>}
          {errorMessage && <p className="notice error">{errorMessage}</p>}
          <form className="grid-form" onSubmit={handleReserve}>
            <label>
              Guest name
              <input value={guestName} onChange={(e) => setGuestName(e.target.value)} placeholder="Alex Carter" />
            </label>

            <label>
              Document type
              <select value={documentType} onChange={(e) => setDocumentType(e.target.value as DocumentType)}>
                <option value="Passport">Passport</option>
                <option value="NationalId">National ID</option>
              </select>
            </label>

            <label>
              Document number
              <input value={documentNumber} onChange={(e) => setDocumentNumber(e.target.value)} placeholder="P1234567" />
            </label>

            <div className="actions-row">
              <button type="submit" disabled={loading}>
                {loading ? 'Reserving...' : 'Confirm Reservation'}
              </button>
              <button
                type="button"
                className="secondary"
                onClick={() => {
                  setSelectedOffer(null)
                  setGuestName('')
                  setDocumentNumber('')
                  setValidationMessage('')
                }}
              >
                Back to Results
              </button>
            </div>
          </form>
        </section>
      )}

      {confirmation && (
        <section className="card confirmation">
          <h2>Reservation Confirmed</h2>
          {validationMessage && <p className="notice warning">{validationMessage}</p>}
          {errorMessage && <p className="notice error">{errorMessage}</p>}
          <p>
            Reference: <strong>{confirmation.reference}</strong>
          </p>
          <p>Provider: {confirmation.provider}</p>
          <p>Hotel: {confirmation.destination}</p>
          <p>Check-in: {confirmation.checkIn} | Check-out: {confirmation.checkOut}</p>
          <p>Total price: {formatMoney(confirmation.totalStayPrice)}</p>
          <p>Cancellation: {confirmation.cancellationPolicy.description}</p>
          <div className="actions-row">
            <button
              type="button"
              onClick={() => {
                setConfirmation(null)
                setSelectedOffer(null)
                setGuestName('')
                setDocumentNumber('')
                setErrorMessage('')
                setValidationMessage('')
              }}
            >
              View Results
            </button>
          </div>
        </section>
      )}
    </div>
  )
}

export default App