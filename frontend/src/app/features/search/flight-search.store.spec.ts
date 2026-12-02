import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { FlightOffer, FlightSearchResponse } from '../../core/api/models';
import { FlightSearchStore } from './flight-search.store';

function offer(
  offerId: string,
  total: number,
  durationMinutes: number,
  departureTime: string,
): FlightOffer {
  return {
    offerId,
    provider: 'GlobalAir',
    flightNumber: 'GA100',
    origin: { code: 'EZE', city: 'Buenos Aires' },
    destination: { code: 'MAD', city: 'Madrid' },
    departureTime,
    arrivalTime: departureTime,
    durationMinutes,
    cabin: 'Economy',
    price: { perPassenger: total, passengers: 1, total, currency: 'USD' },
  };
}

describe('FlightSearchStore', () => {
  let store: FlightSearchStore;
  let http: HttpTestingController;

  const offers = [
    offer('expensive', 300, 120, '2027-01-15T18:00:00-03:00'),
    offer('cheap', 100, 400, '2027-01-15T08:00:00-03:00'),
    offer('mid', 200, 90, '2027-01-15T12:00:00-03:00'),
  ];

  const response: FlightSearchResponse = {
    criteria: {
      origin: 'EZE',
      destination: 'MAD',
      departureDate: '2027-01-15',
      passengers: 1,
      cabin: 'Economy',
    },
    isInternational: true,
    requiredDocument: 'Passport',
    results: offers,
    offersExpireAt: '2027-01-15T12:00:00Z',
    warnings: [],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    store = TestBed.inject(FlightSearchStore);
    http = TestBed.inject(HttpTestingController);
    store.response.set(response);
  });

  afterEach(() => {
    http.verify();
  });

  it('sorts by price from low to high', () => {
    store.sortBy.set('price-asc');

    expect(store.sortedResults().map((item) => item.offerId)).toEqual(['cheap', 'mid', 'expensive']);
  });

  it('sorts by price from high to low', () => {
    store.sortBy.set('price-desc');

    expect(store.sortedResults().map((item) => item.offerId)).toEqual(['expensive', 'mid', 'cheap']);
  });

  it('sorts by shortest duration', () => {
    store.sortBy.set('duration');

    expect(store.sortedResults().map((item) => item.offerId)).toEqual(['mid', 'expensive', 'cheap']);
  });

  it('sorts by earliest departure', () => {
    store.sortBy.set('departure');

    expect(store.sortedResults().map((item) => item.offerId)).toEqual(['cheap', 'mid', 'expensive']);
  });

  it('does not call the API when the sort changes', () => {
    store.sortBy.set('price-desc');
    store.sortBy.set('duration');
    store.sortBy.set('departure');
    store.sortBy.set('price-asc');

    http.verify();
  });
});
