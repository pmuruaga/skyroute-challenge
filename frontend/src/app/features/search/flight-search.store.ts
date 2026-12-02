import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Subscription } from 'rxjs';

import { SkyrouteApi } from '../../core/api/skyroute-api';
import { FlightOffer, FlightSearchResponse, SearchCriteria } from '../../core/api/models';

export type SortBy = 'price-asc' | 'price-desc' | 'duration' | 'departure';

const UNAVAILABLE_ERROR = 'No airline is available right now. Please try again.';
const GENERIC_ERROR = 'Something went wrong. Please try again.';

@Injectable({ providedIn: 'root' })
export class FlightSearchStore {
  private readonly api = inject(SkyrouteApi);
  private request: Subscription | null = null;

  readonly response = signal<FlightSearchResponse | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly sortBy = signal<SortBy>('price-asc');

  readonly sortedResults = computed(() => {
    const results = this.response()?.results ?? [];
    const copy = [...results];
    const sortBy = this.sortBy();

    switch (sortBy) {
      case 'price-asc':
        return copy.sort((a, b) => a.price.total - b.price.total);
      case 'price-desc':
        return copy.sort((a, b) => b.price.total - a.price.total);
      case 'duration':
        return copy.sort((a, b) => a.durationMinutes - b.durationMinutes);
      case 'departure':
        return copy.sort((a, b) => Date.parse(a.departureTime) - Date.parse(b.departureTime));
    }
  });

  search(criteria: SearchCriteria): void {
    this.request?.unsubscribe();
    this.loading.set(true);
    this.error.set(null);

    this.request = this.api.searchFlights(criteria).subscribe({
      next: (response) => {
        this.response.set(response);
        this.loading.set(false);
        this.request = null;
      },
      error: (error: unknown) => {
        this.response.set(null);
        this.loading.set(false);
        this.error.set(searchErrorMessage(error));
        this.request = null;
      },
    });
  }

  findOffer(offerId: string): FlightOffer | undefined {
    return this.response()?.results.find((offer) => offer.offerId === offerId);
  }
}

function searchErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return GENERIC_ERROR;
  }

  if (error.status === 503) {
    return UNAVAILABLE_ERROR;
  }

  if (error.status === 400) {
    return firstValidationMessage(error.error) ?? GENERIC_ERROR;
  }

  return GENERIC_ERROR;
}

function firstValidationMessage(body: unknown): string | null {
  const parsed = typeof body === 'string' ? parseJson(body) : body;
  if (!parsed || typeof parsed !== 'object' || !('errors' in parsed)) {
    return null;
  }

  const errors = parsed.errors;
  if (!errors || typeof errors !== 'object') {
    return null;
  }

  for (const value of Object.values(errors)) {
    if (Array.isArray(value) && typeof value[0] === 'string') {
      return value[0];
    }
    if (typeof value === 'string') {
      return value;
    }
  }

  return null;
}

function parseJson(value: string): unknown {
  try {
    return JSON.parse(value) as unknown;
  } catch {
    return null;
  }
}
