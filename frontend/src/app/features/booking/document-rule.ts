import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

import { DocumentType } from '../../core/api/models';

export interface DocumentRule {
  label: string;
  hint: string;
  validators: ValidatorFn[];
}

const PASSPORT = /^[A-Za-z0-9]{6,9}$/;
const NATIONAL_ID = /^\d{7,8}$/;

export function documentRule(type: DocumentType): DocumentRule {
  if (type === 'Passport') {
    return {
      label: 'Passport Number',
      hint: '6 to 9 letters or digits',
      validators: [requiredValue, matches(PASSPORT)],
    };
  }

  return {
    label: 'National ID',
    hint: '7 or 8 digits, no dots',
    validators: [requiredValue, matches(NATIONAL_ID)],
  };
}

export function normalizeDocument(value: string): string {
  return value.replace(/\s+/g, '').toUpperCase();
}

function requiredValue(control: AbstractControl): ValidationErrors | null {
  return String(control.value ?? '').trim() ? null : { required: true };
}

function matches(pattern: RegExp): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const raw = String(control.value ?? '');
    if (!raw.trim()) {
      return null;
    }
    return pattern.test(normalizeDocument(raw)) ? null : { pattern: true };
  };
}
