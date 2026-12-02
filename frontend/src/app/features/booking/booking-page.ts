import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';

import { SkyrouteApi } from '../../core/api/skyroute-api';
import { CabinClass, FlightOffer, SearchCriteria } from '../../core/api/models';
import { DurationPipe } from '../../shared/duration.pipe';
import { LocalTimePipe } from '../../shared/local-time.pipe';
import { FlightSearchStore } from '../search/flight-search.store';
import { documentRule, normalizeDocument } from './document-rule';

const GENERIC = 'Something went wrong. Please try again.';

@Component({
  selector: 'app-booking-page',
  imports: [ReactiveFormsModule, DatePipe, LocalTimePipe, DurationPipe],
  providers: [CurrencyPipe],
  templateUrl: './booking-page.html',
  styleUrl: './booking-page.scss',
})
export class BookingPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(SkyrouteApi);
  private readonly fb = inject(FormBuilder);
  private readonly currencyPipe = inject(CurrencyPipe);
  protected readonly store = inject(FlightSearchStore);

  private readonly offerId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('offerId') ?? '')),
    { initialValue: this.route.snapshot.paramMap.get('offerId') ?? '' },
  );

  protected readonly offer = computed(() => this.store.findOffer(this.offerId()));
  protected readonly documentType = computed(
    () => this.store.response()?.requiredDocument ?? 'Passport',
  );
  protected readonly rule = computed(() => documentRule(this.documentType()));
  protected readonly submitting = signal(false);
  protected readonly expired = signal(false);
  protected readonly serverError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100), twoWords]],
    email: ['', [Validators.required, Validators.email]],
    documentNumber: [''],
  });

  constructor() {
    effect(() => {
      const offer = this.offer();
      if (offer) {
        return;
      }
      const criteria = untracked(() => this.store.response()?.criteria);
      untracked(() => this.goToSearch(criteria));
    });

    effect(() => {
      const control = this.form.controls.documentNumber;
      control.setValidators(this.rule().validators);
      control.updateValueAndValidity({ emitEvent: false });
    });

    for (const control of Object.values(this.form.controls)) {
      control.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
        if (control.hasError('server')) {
          control.updateValueAndValidity({ emitEvent: false });
        }
      });
    }
  }

  protected money(amount: number): string {
    const formatted = this.currencyPipe.transform(amount, 'USD', 'code', '1.2-2') ?? '';
    return formatted.replace(/^USD(?=\d)/, 'USD ');
  }

  protected cabinLabel(cabin: CabinClass): string {
    return cabin === 'First' ? 'First Class' : cabin;
  }

  protected passengerLabel(count: number): string {
    return count === 1 ? 'passenger' : 'passengers';
  }

  protected dayOffset(offer: FlightOffer): number {
    return arrivalDayOffset(offer.departureTime, offer.arrivalTime);
  }

  protected showError(name: 'fullName' | 'email' | 'documentNumber'): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected back(): void {
    this.goToSearch(this.store.response()?.criteria);
  }

  protected searchAgain(): void {
    const criteria = this.store.response()?.criteria;
    if (criteria) {
      this.store.search(criteria);
    }
    this.goToSearch(criteria);
  }

  protected submit(): void {
    this.serverError.set(null);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const offer = this.offer();
    if (!offer) {
      return;
    }

    const value = this.form.getRawValue();
    this.submitting.set(true);
    this.api
      .createBooking({
        offerId: offer.offerId,
        passenger: {
          fullName: value.fullName.trim(),
          email: value.email.trim(),
          documentNumber: normalizeDocument(value.documentNumber),
        },
      })
      .subscribe({
        next: (booking) => {
          this.submitting.set(false);
          void this.router.navigate(['/booking/confirmation', booking.reference]);
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.applyError(error);
        },
      });
  }

  private goToSearch(criteria: SearchCriteria | undefined): void {
    void this.router.navigate(['/search'], {
      queryParams: criteria
        ? {
            origin: criteria.origin,
            destination: criteria.destination,
            departureDate: criteria.departureDate.slice(0, 10),
            passengers: criteria.passengers,
            cabin: criteria.cabin,
          }
        : {},
    });
  }

  private applyError(error: unknown): void {
    if (!(error instanceof HttpErrorResponse)) {
      this.serverError.set(GENERIC);
      return;
    }

    if (error.status === 404) {
      this.expired.set(true);
      return;
    }

    if (error.status !== 400) {
      this.serverError.set(GENERIC);
      return;
    }

    const messages = validationMessages(error.error);
    const leftovers: string[] = [];
    for (const [key, message] of Object.entries(messages)) {
      const name = controlName(key);
      if (!name) {
        leftovers.push(message);
        continue;
      }
      const control = this.form.controls[name];
      control.setErrors({ server: message });
      control.markAsTouched();
    }
    this.serverError.set(leftovers[0] ?? (Object.keys(messages).length === 0 ? GENERIC : null));
  }
}

function twoWords(control: AbstractControl): ValidationErrors | null {
  const value = String(control.value ?? '').trim();
  if (!value) {
    return null;
  }
  return value.split(/\s+/).length >= 2 ? null : { twoWords: true };
}

function controlName(key: string): 'fullName' | 'email' | 'documentNumber' | null {
  switch (key.toLowerCase()) {
    case 'passenger.fullname':
      return 'fullName';
    case 'passenger.email':
      return 'email';
    case 'passenger.documentnumber':
      return 'documentNumber';
    default:
      return null;
  }
}

function validationMessages(body: unknown): Record<string, string> {
  const parsed = typeof body === 'string' ? parseJson(body) : body;
  if (!parsed || typeof parsed !== 'object' || !('errors' in parsed)) {
    return {};
  }
  const errors = parsed.errors;
  if (!errors || typeof errors !== 'object') {
    return {};
  }

  const messages: Record<string, string> = {};
  for (const [key, value] of Object.entries(errors)) {
    if (Array.isArray(value) && typeof value[0] === 'string') {
      messages[key] = value[0];
    } else if (typeof value === 'string') {
      messages[key] = value;
    }
  }
  return messages;
}

function parseJson(value: string): unknown {
  try {
    return JSON.parse(value) as unknown;
  } catch {
    return null;
  }
}

function arrivalDayOffset(departureTime: string, arrivalTime: string): number {
  const start = Date.parse(`${departureTime.slice(0, 10)}T00:00:00Z`);
  const end = Date.parse(`${arrivalTime.slice(0, 10)}T00:00:00Z`);
  if (Number.isNaN(start) || Number.isNaN(end)) {
    return 0;
  }
  return Math.round((end - start) / 86_400_000);
}
