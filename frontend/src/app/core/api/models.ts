export type CabinClass = 'Economy' | 'Business' | 'First';

export type DocumentType = 'NationalId' | 'Passport';

export interface Airport {
  code: string;
  name: string;
  city: string;
  countryCode: string;
  countryName: string;
}

export interface Price {
  perPassenger: number;
  passengers: number;
  total: number;
  currency: string;
}

export interface FlightOffer {
  offerId: string;
  provider: string;
  flightNumber: string;
  origin: { code: string; city: string };
  destination: { code: string; city: string };
  departureTime: string;
  arrivalTime: string;
  durationMinutes: number;
  cabin: CabinClass;
  price: Price;
}

export interface SearchCriteria {
  origin: string;
  destination: string;
  departureDate: string;
  passengers: number;
  cabin: CabinClass;
}

export interface ProviderWarning {
  provider: string;
  message: string;
}

export interface FlightSearchResponse {
  criteria: SearchCriteria;
  isInternational: boolean;
  requiredDocument: DocumentType;
  results: FlightOffer[];
  offersExpireAt: string;
  warnings: ProviderWarning[];
}

export interface CreateBookingRequest {
  offerId: string;
  passenger: {
    fullName: string;
    email: string;
    documentNumber: string;
  };
}

export interface Booking {
  reference: string;
  status: 'Confirmed';
  createdAt: string;
  flight: {
    provider: string;
    flightNumber: string;
    origin: { code: string; city: string };
    destination: { code: string; city: string };
    departureTime: string;
    arrivalTime: string;
    cabin: CabinClass;
  };
  passenger: {
    fullName: string;
    email: string;
    documentType: DocumentType;
    documentNumber: string;
  };
  price: Price;
}
