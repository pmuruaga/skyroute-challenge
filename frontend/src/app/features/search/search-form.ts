import { Component, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators, AbstractControl, ValidationErrors } from '@angular/forms';

import { SkyrouteApi } from '../../core/api/skyroute-api';
import { Airport, CabinClass, SearchCriteria } from '../../core/api/models';
import { SearchFormSeed, todayIso } from './search-criteria';

@Component({
  selector: 'app-search-form',
  imports: [ReactiveFormsModule],
  templateUrl: './search-form.html',
  styleUrl: './search-form.scss',
})
export class SearchForm {
  private readonly api = inject(SkyrouteApi);
  private readonly fb = inject(FormBuilder);

  readonly seed = input.required<SearchFormSeed>();
  readonly loading = input(false);
  readonly searched = output<SearchCriteria>();

  protected readonly airports = signal<Airport[]>([]);
  protected readonly airportsError = signal<string | null>(null);
  protected readonly today = todayIso();
  protected readonly passengerCounts = [1, 2, 3, 4, 5, 6, 7, 8, 9];
  protected readonly cabins: { value: CabinClass; label: string }[] = [
    { value: 'Economy', label: 'Economy' },
    { value: 'Business', label: 'Business' },
    { value: 'First', label: 'First Class' },
  ];

  protected readonly form = this.fb.nonNullable.group(
    {
      origin: ['', Validators.required],
      destination: ['', Validators.required],
      departureDate: ['', [Validators.required, notBeforeToday]],
      passengers: [1, [Validators.required, Validators.min(1), Validators.max(9)]],
      cabin: this.fb.nonNullable.control<CabinClass>('Economy', Validators.required),
    },
    { validators: distinctAirports },
  );

  constructor() {
    effect(() => {
      this.form.patchValue(this.seed(), { emitEvent: false });
      this.form.markAsUntouched();
    });

    this.api
      .getAirports()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (airports) => {
          this.airports.set(
            [...airports].sort(
              (a, b) => a.city.localeCompare(b.city) || a.code.localeCompare(b.code),
            ),
          );
        },
        error: () => {
          this.airportsError.set('Could not load airports. Please refresh the page.');
        },
      });
  }

  protected airportLabel(airport: Airport): string {
    return `${airport.city} (${airport.code}), ${airport.countryName}`;
  }

  protected showError(name: 'origin' | 'destination' | 'departureDate' | 'passengers' | 'cabin'): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected showSameAirport(): boolean {
    const origin = this.form.controls.origin;
    const destination = this.form.controls.destination;
    return this.form.hasError('sameAirport') && (origin.touched || destination.touched);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.searched.emit({
      origin: value.origin,
      destination: value.destination,
      departureDate: value.departureDate,
      passengers: Number(value.passengers),
      cabin: value.cabin,
    });
  }
}

function notBeforeToday(control: AbstractControl): ValidationErrors | null {
  const value = control.value as string;
  if (!value || value >= todayIso()) {
    return null;
  }
  return { pastDate: true };
}

function distinctAirports(group: AbstractControl): ValidationErrors | null {
  const origin = group.get('origin')?.value as string;
  const destination = group.get('destination')?.value as string;
  if (!origin || !destination || origin !== destination) {
    return null;
  }
  return { sameAirport: true };
}
