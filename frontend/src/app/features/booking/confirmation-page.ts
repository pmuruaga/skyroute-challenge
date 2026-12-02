import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';

import { SkyrouteApi } from '../../core/api/skyroute-api';
import { Booking, CabinClass, DocumentType } from '../../core/api/models';
import { DurationPipe } from '../../shared/duration.pipe';
import { LocalTimePipe } from '../../shared/local-time.pipe';
import { documentRule } from './document-rule';

@Component({
  selector: 'app-confirmation-page',
  imports: [LocalTimePipe, DurationPipe],
  providers: [CurrencyPipe],
  templateUrl: './confirmation-page.html',
  styleUrl: './confirmation-page.scss',
})
export class ConfirmationPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(SkyrouteApi);
  private readonly currencyPipe = inject(CurrencyPipe);

  protected readonly booking = signal<Booking | null>(null);
  protected readonly loading = signal(true);
  protected readonly notFound = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    const reference = this.route.snapshot.paramMap.get('reference') ?? '';
    this.api
      .getBooking(reference)
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (booking) => {
          this.booking.set(booking);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          if (error instanceof HttpErrorResponse && error.status === 404) {
            this.notFound.set(true);
            return;
          }
          this.error.set('Something went wrong. Please try again.');
        },
      });
  }

  protected money(amount: number): string {
    const formatted = this.currencyPipe.transform(amount, 'USD', 'code', '1.2-2') ?? '';
    return formatted.replace(/^USD(?=\d)/, 'USD ');
  }

  protected cabinLabel(cabin: CabinClass): string {
    return cabin === 'First' ? 'First Class' : cabin;
  }

  protected documentLabel(type: DocumentType): string {
    return documentRule(type).label;
  }

  protected passengerLabel(count: number): string {
    return count === 1 ? 'passenger' : 'passengers';
  }

  protected durationMinutes(booking: Booking): number {
    const minutes = Math.round(
      (Date.parse(booking.flight.arrivalTime) - Date.parse(booking.flight.departureTime)) / 60_000,
    );
    return Number.isFinite(minutes) && minutes > 0 ? minutes : 0;
  }

  protected dayOffset(booking: Booking): number {
    const start = Date.parse(`${booking.flight.departureTime.slice(0, 10)}T00:00:00Z`);
    const end = Date.parse(`${booking.flight.arrivalTime.slice(0, 10)}T00:00:00Z`);
    if (Number.isNaN(start) || Number.isNaN(end)) {
      return 0;
    }
    return Math.round((end - start) / 86_400_000);
  }

  protected newSearch(): void {
    void this.router.navigate(['/search']);
  }
}
