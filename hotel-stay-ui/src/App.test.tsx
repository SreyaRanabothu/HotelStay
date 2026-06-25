import { describe, it, expect, beforeEach, vi } from 'vitest'
import { render, screen, fireEvent, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import App from './App'

// Mock fetch
global.fetch = vi.fn()

describe('App - Hotel Stay UI', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  describe('Search Form Rendering', () => {
    it('should render search form with all fields', () => {
      render(<App />)
      
      expect(screen.getByText('Search Hotels')).toBeInTheDocument()
      expect(screen.getByLabelText(/destination/i)).toBeInTheDocument()
      expect(screen.getByLabelText(/check-in/i)).toBeInTheDocument()
      expect(screen.getByLabelText(/check-out/i)).toBeInTheDocument()
      expect(screen.getByLabelText(/room type/i)).toBeInTheDocument()
      expect(screen.getByRole('button', { name: /search/i })).toBeInTheDocument()
    })

    it('should render all city options in destination dropdown', () => {
      render(<App />)
      
      const selectElement = screen.getByLabelText(/destination/i)
      const options = selectElement.querySelectorAll('option')
      
      const cityValues = Array.from(options).map(opt => opt.value).filter(v => v)
      expect(cityValues).toContain('Hyderabad')
      expect(cityValues).toContain('Delhi')
      expect(cityValues).toContain('Paris')
      expect(cityValues).toContain('Tokyo')
      expect(cityValues).toContain('New York')
    })

    it('should start with empty search fields', () => {
      render(<App />)
      
      const destinationInput = screen.getByLabelText(/destination/i) as HTMLSelectElement
      const checkInInput = screen.getByLabelText(/check-in/i) as HTMLInputElement
      const checkOutInput = screen.getByLabelText(/check-out/i) as HTMLInputElement
      
      expect(destinationInput.value).toBe('')
      expect(checkInInput.value).toBe('')
      expect(checkOutInput.value).toBe('')
    })
  })

  describe('Form Validation', () => {
    it('should show validation error when searching without destination', async () => {
      const user = userEvent.setup()
      render(<App />)
      
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-12')
      await user.click(searchButton)
      
      await waitFor(() => {
        expect(screen.getByText(/destination, check-in, and check-out are required/i)).toBeInTheDocument()
      })
    })

    it('should show validation error when checking out before checking in', async () => {
      const user = userEvent.setup()
      render(<App />)
      
      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-15')
      await user.type(checkOutInput, '2026-07-10')
      await user.click(searchButton)
      
      await waitFor(() => {
        expect(screen.getByText(/check-out must be after check-in/i)).toBeInTheDocument()
      })
    })

    it('should show validation error when check-in equals check-out', async () => {
      const user = userEvent.setup()
      render(<App />)
      
      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-10')
      await user.click(searchButton)
      
      await waitFor(() => {
        expect(screen.getByText(/check-out must be after check-in/i)).toBeInTheDocument()
      })
    })
  })

  describe('Search Results Flow', () => {
    it('should display results after successful search', async () => {
      const mockResults = [
        {
          offerId: 'PS-100',
          provider: 'PremierStays',
          hotelName: 'Premier Downtown',
          destination: 'Paris',
          roomType: 'Deluxe',
          perNightRate: 180,
          totalStayPrice: 360,
          cancellationPolicy: { type: 'FreeCancellation', description: 'Free up to 48h' },
          starRating: 5,
          amenities: ['WiFi', 'Breakfast']
        }
      ]

      global.fetch = vi.fn(() =>
        Promise.resolve({
          ok: true,
          json: () => Promise.resolve(mockResults),
        })
      ) as any

      const user = userEvent.setup()
      render(<App />)
      
      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-12')
      await user.click(searchButton)
      
      await waitFor(() => {
        const row = screen.getByText('Premier Downtown').closest('tr')
        expect(row).toBeTruthy()
        expect(within(row as HTMLElement).getByText('Deluxe')).toBeInTheDocument()
      })
    })

    it('should show error message on failed search', async () => {
      global.fetch = vi.fn(() =>
        Promise.resolve({
          ok: false,
          json: () => Promise.resolve({ message: 'Server error' }),
        })
      ) as any

      const user = userEvent.setup()
      render(<App />)
      
      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-12')
      await user.click(searchButton)
      
      await waitFor(() => {
        expect(screen.getByText(/server error/i)).toBeInTheDocument()
      })
    })

    it('should show empty state before search', () => {
      render(<App />)
      
      expect(screen.getByText(/no hotels yet/i)).toBeInTheDocument()
    })
  })

  describe('Results Sorting', () => {
    it('should toggle sort order', async () => {
      const mockResults = [
        {
          offerId: 'PS-100',
          provider: 'PremierStays',
          hotelName: 'Expensive Hotel',
          destination: 'Paris',
          roomType: 'Suite',
          perNightRate: 300,
          totalStayPrice: 900,
          cancellationPolicy: { type: 'FreeCancellation', description: 'Free' },
          starRating: 5,
          amenities: []
        },
        {
          offerId: 'BN-100',
          provider: 'BudgetNests',
          hotelName: 'Budget Hotel',
          destination: 'Paris',
          roomType: 'Standard',
          perNightRate: 80,
          totalStayPrice: 240,
          cancellationPolicy: { type: 'Flexible', description: 'Flexible' },
          starRating: null,
          amenities: []
        }
      ]

      global.fetch = vi.fn(() =>
        Promise.resolve({
          ok: true,
          json: () => Promise.resolve(mockResults),
        })
      ) as any

      const user = userEvent.setup()
      render(<App />)
      
      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-13')
      await user.click(searchButton)
      
      await waitFor(() => {
        expect(screen.getByText(/Low to High/i)).toBeInTheDocument()
      })
      
      const sortButton = screen.getByRole('button', { name: /sort/i })
      await user.click(sortButton)
      
      await waitFor(() => {
        expect(screen.getByText(/High to Low/i)).toBeInTheDocument()
      })
    })
  })

  describe('Reservation Flow', () => {
    it('should hide results and show reservation form when reserve is clicked', async () => {
      const mockResults = [
        {
          offerId: 'PS-100',
          provider: 'PremierStays',
          hotelName: 'Premier Hotel',
          destination: 'Paris',
          roomType: 'Deluxe',
          perNightRate: 180,
          totalStayPrice: 360,
          cancellationPolicy: { type: 'FreeCancellation', description: 'Free' },
          starRating: 5,
          amenities: []
        }
      ]

      global.fetch = vi.fn(() =>
        Promise.resolve({
          ok: true,
          json: () => Promise.resolve(mockResults),
        })
      ) as any

      const user = userEvent.setup()
      render(<App />)
      
      // Search first
      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-12')
      await user.click(searchButton)
      
      // Results should show
      await waitFor(() => {
        expect(screen.getByText('Premier Hotel')).toBeInTheDocument()
      })
      
      // Click reserve
      const reserveButton = screen.getByRole('button', { name: /reserve/i })
      await user.click(reserveButton)
      
      // Results table should be hidden
      await waitFor(() => {
        expect(screen.queryByRole('table')).not.toBeInTheDocument()
      })
      
      // Reservation form should show
      expect(screen.getByText('Reservation Details')).toBeInTheDocument()
      expect(screen.getByLabelText(/guest name/i)).toBeInTheDocument()
    })
  })

  describe('Document Type Validation', () => {
    it('should render document type selection during reservation', async () => {
      const mockResults = [
        {
          offerId: 'PS-100',
          provider: 'PremierStays',
          hotelName: 'Premier Hotel',
          destination: 'Paris',
          roomType: 'Deluxe',
          perNightRate: 180,
          totalStayPrice: 360,
          cancellationPolicy: { type: 'FreeCancellation', description: 'Free' },
          starRating: 5,
          amenities: []
        }
      ]

      global.fetch = vi.fn(() =>
        Promise.resolve({
          ok: true,
          json: () => Promise.resolve(mockResults),
        })
      ) as any

      const user = userEvent.setup()
      render(<App />)

      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })

      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-12')
      await user.click(searchButton)

      await waitFor(() => {
        expect(screen.getByText('Premier Hotel')).toBeInTheDocument()
      })

      await user.click(screen.getByRole('button', { name: /reserve/i }))

      await waitFor(() => {
        const documentTypeSelect = screen.getByLabelText(/document type/i)
        expect(documentTypeSelect).toBeInTheDocument()
        expect(screen.getByRole('option', { name: /passport/i })).toBeInTheDocument()
        expect(screen.getByRole('option', { name: /national id/i })).toBeInTheDocument()
      })
    })
  })

  describe('Backend Connectivity', () => {
    it('should show error when API is unreachable', async () => {
      global.fetch = vi.fn(() =>
        Promise.reject(new Error('Failed to fetch'))
      ) as any

      const user = userEvent.setup()
      render(<App />)
      
      const destinationInput = screen.getByLabelText(/destination/i)
      const checkInInput = screen.getByLabelText(/check-in/i)
      const checkOutInput = screen.getByLabelText(/check-out/i)
      const searchButton = screen.getByRole('button', { name: /search/i })
      
      await user.selectOptions(destinationInput, 'Paris')
      await user.type(checkInInput, '2026-07-10')
      await user.type(checkOutInput, '2026-07-12')
      await user.click(searchButton)
      
      await waitFor(() => {
        expect(screen.getByText(/could not reach backend api/i)).toBeInTheDocument()
      })
    })
  })
})
