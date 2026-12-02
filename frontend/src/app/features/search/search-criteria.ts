import { ParamMap } from '@angular/router';

import { CabinClass, SearchCriteria } from '../../core/api/models';

const DATE = /^\d{4}-\d{2}-\d{2}$/;

export interface SearchFormSeed {
  origin: string;
  destination: string;
  departureDate: string;
  passengers: number;
  cabin: CabinClass;
}

export function isCabin(value: string | null): value is CabinClass {
  return value === 'Economy' || value === 'Business' || value === 'First';
}

export function criteriaFromParams(params: ParamMap): SearchCriteria | null {
  const origin = params.get('origin')?.trim() ?? '';
  const destination = params.get('destination')?.trim() ?? '';
  const departureDate = (params.get('departureDate') ?? '').slice(0, 10);
  const passengers = Number(params.get('passengers'));
  const cabin = params.get('cabin');

  if (!origin || !destination || origin === destination) {
    return null;
  }
  if (!DATE.test(departureDate)) {
    return null;
  }
  if (!Number.isInteger(passengers) || passengers < 1 || passengers > 9) {
    return null;
  }
  if (!isCabin(cabin)) {
    return null;
  }

  return { origin, destination, departureDate, passengers, cabin };
}

export function formSeedFromParams(params: ParamMap): SearchFormSeed {
  const cabin = params.get('cabin');
  const passengers = Number(params.get('passengers'));
  const departureDate = (params.get('departureDate') ?? '').slice(0, 10);

  return {
    origin: params.get('origin') ?? '',
    destination: params.get('destination') ?? '',
    departureDate: DATE.test(departureDate) ? departureDate : '',
    passengers: Number.isInteger(passengers) && passengers >= 1 && passengers <= 9 ? passengers : 1,
    cabin: isCabin(cabin) ? cabin : 'Economy',
  };
}

export function sameCriteria(left: SearchCriteria, right: SearchCriteria): boolean {
  return (
    left.origin === right.origin &&
    left.destination === right.destination &&
    left.departureDate.slice(0, 10) === right.departureDate.slice(0, 10) &&
    left.passengers === right.passengers &&
    left.cabin === right.cabin
  );
}

export function criteriaKey(criteria: SearchCriteria): string {
  return [
    criteria.origin,
    criteria.destination,
    criteria.departureDate.slice(0, 10),
    String(criteria.passengers),
    criteria.cabin,
  ].join('|');
}

export function todayIso(): string {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}
