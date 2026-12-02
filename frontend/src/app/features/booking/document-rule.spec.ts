import { FormControl } from '@angular/forms';

import { DocumentType } from '../../core/api/models';
import { documentRule } from './document-rule';

function accepts(type: DocumentType, value: string): boolean {
  return new FormControl(value, documentRule(type).validators).valid;
}

describe('documentRule', () => {
  it('accepts passport numbers of 6 to 9 letters or digits', () => {
    expect(accepts('Passport', 'AAB123456')).toBe(true);
    expect(accepts('Passport', 'ab1234')).toBe(true);
    expect(accepts('Passport', '12345')).toBe(false);
    expect(accepts('Passport', 'ABC-1234')).toBe(false);
  });

  it('accepts a national id of 7 or 8 digits', () => {
    expect(accepts('NationalId', '12345678')).toBe(true);
    expect(accepts('NationalId', '1234567')).toBe(true);
    expect(accepts('NationalId', '123456')).toBe(false);
    expect(accepts('NationalId', 'AB123456')).toBe(false);
  });

  it('uses the document labels from the route', () => {
    expect(documentRule('Passport').label).toBe('Passport Number');
    expect(documentRule('NationalId').label).toBe('National ID');
  });
});
