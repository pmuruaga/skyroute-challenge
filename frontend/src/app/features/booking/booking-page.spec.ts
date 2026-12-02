import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { API_BASE_URL } from '../../core/api/api.config';
import { DocumentType, FlightOffer, FlightSearchResponse } from '../../core/api/models';
import { FlightSearchStore } from '../search/flight-search.store';
import { BookingPage } from './booking-page';

const OFFER_ID = '3f6c2a1e-8b4d-4c7a-9e21-5d0b7a9c4f10';

function offer(destinationCode: string, city: string): FlightOffer {
  return {
    offerId: OFFER_ID,
    provider: 'GlobalAir',
    flightNumber: 'GA100',
    origin: { code: 'EZE', city: 'Buenos Aires' },
    destination: { code: destinationCode, city },
    departureTime: '2027-01-15T22:30:00-03:00',
    arrivalTime: '2027-01-16T15:45:00+01:00',
    durationMinutes: 795,
    cabin: 'Economy',
    price: { perPassenger: 690, passengers: 2, total: 1380, currency: 'USD' },
  };
}

function response(requiredDocument: DocumentType): FlightSearchResponse {
  const international = requiredDocument === 'Passport';
  return {
    criteria: {
      origin: 'EZE',
      destination: international ? 'MAD' : 'COR',
      departureDate: '2027-01-15',
      passengers: 2,
      cabin: 'Economy',
    },
    isInternational: international,
    requiredDocument,
    results: [offer(international ? 'MAD' : 'COR', international ? 'Madrid' : 'Córdoba')],
    offersExpireAt: '2027-01-15T19:20:00Z',
    warnings: [],
  };
}

describe('BookingPage', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<BookingPage>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BookingPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: '', pathMatch: 'full', children: [] },
          { path: 'search', children: [] },
          { path: 'booking/confirmation/:reference', children: [] },
        ]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { paramMap: convertToParamMap({ offerId: OFFER_ID }) },
            paramMap: of(convertToParamMap({ offerId: OFFER_ID })),
          },
        },
      ],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
  });

  async function setup(requiredDocument: DocumentType): Promise<void> {
    TestBed.inject(FlightSearchStore).response.set(response(requiredDocument));
    fixture = TestBed.createComponent(BookingPage);
    await fixture.whenStable();
  }

  afterEach(() => {
    http?.verify();
  });

  it('asks for a national id on a domestic offer', async () => {
    await setup('NationalId');

    expect(fixture.nativeElement.textContent).toContain('National ID');
  });

  it('asks for a passport on an international offer', async () => {
    await setup('Passport');

    expect(fixture.nativeElement.textContent).toContain('Passport Number');
  });

  it('shows the expired offer notice when booking returns 404', async () => {
    await setup('Passport');
    const root = fixture.nativeElement as HTMLElement;
    setInput(root, '#fullName', 'Pablo Muruaga');
    setInput(root, '#email', 'pablo@example.com');
    setInput(root, '#documentNumber', 'AAB123456');
    await fixture.whenStable();

    (root.querySelector('button[type="submit"]') as HTMLButtonElement).click();

    const request = http.expectOne(`${API_BASE_URL}/api/bookings`);
    expect(request.request.method).toBe('POST');
    request.flush({ title: 'Not Found' }, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(root.textContent).toContain('This offer has expired. Please search again.');
  });
});

function setInput(root: HTMLElement, selector: string, value: string): void {
  const input = root.querySelector(selector) as HTMLInputElement;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}
