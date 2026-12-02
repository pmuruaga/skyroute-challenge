import { DatePipe } from '@angular/common';
import { Pipe, PipeTransform } from '@angular/core';

@Pipe({ name: 'localTime' })
export class LocalTimePipe implements PipeTransform {
  private readonly datePipe = new DatePipe('en-US');

  transform(value: string | null | undefined): string {
    if (!value) {
      return '';
    }

    const offset = /([+-]\d{2}:\d{2}|Z)$/.exec(value)?.[1];
    const timezone = !offset || offset === 'Z' ? '+0000' : offset.replace(':', '');

    return this.datePipe.transform(value, 'HH:mm', timezone) ?? '';
  }
}
