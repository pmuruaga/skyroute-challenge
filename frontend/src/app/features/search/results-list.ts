import { CurrencyPipe } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { Router } from '@angular/router';

import { CabinClass, FlightOffer } from '../../core/api/models';
import { DurationPipe } from '../../shared/duration.pipe';
import { LocalTimePipe } from '../../shared/local-time.pipe';
import { FlightSearchStore, SortBy } from './flight-search.store';

@Component({
  selector: 'app-results-list',
  imports: [DurationPipe, LocalTimePipe],
  providers: [CurrencyPipe],
  templateUrl: './results-list.html',
  styleUrl: './results-list.scss',
})
export class ResultsList {
  private readonly router = inject(Router);
  private readonly currencyPipe = inject(CurrencyPipe);
  protected readonly store = inject(FlightSearchStore);

  readonly active = input(false);

  protected readonly sortOptions: { value: SortBy; label: string }[] = [
    { value: 'price-asc', label: 'Price low to high' },
    { value: 'price-desc', label: 'Price high to low' },
    { value: 'duration', label: 'Shortest duration' },
    { value: 'departure', label: 'Earliest departure' },
  ];

  protected onSort(event: Event): void {
    this.store.sortBy.set((event.target as HTMLSelectElement).value as SortBy);
  }

  protected dayOffset(offer: FlightOffer): number {
    const start = Date.parse(`${offer.departureTime.slice(0, 10)}T00:00:00Z`);
    const end = Date.parse(`${offer.arrivalTime.slice(0, 10)}T00:00:00Z`);
    if (Number.isNaN(start) || Number.isNaN(end)) {
      return 0;
    }
    return Math.round((end - start) / 86_400_000);
  }

  protected cabinLabel(cabin: CabinClass): string {
    return cabin === 'First' ? 'First Class' : cabin;
  }

  protected money(amount: number): string {
    const formatted = this.currencyPipe.transform(amount, 'USD', 'code', '1.2-2') ?? '';
    return formatted.replace(/^USD(?=\d)/, 'USD ');
  }

  protected select(offer: FlightOffer): void {
    void this.router.navigate(['/booking', offer.offerId]);
  }
}
