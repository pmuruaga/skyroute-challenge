import { Component, computed, effect, inject, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';

import { SearchCriteria } from '../../core/api/models';
import { FlightSearchStore } from './flight-search.store';
import { criteriaFromParams, criteriaKey, formSeedFromParams, sameCriteria } from './search-criteria';
import { ResultsList } from './results-list';
import { SearchForm } from './search-form';

@Component({
  selector: 'app-search-page',
  imports: [SearchForm, ResultsList],
  templateUrl: './search-page.html',
  styleUrl: './search-page.scss',
})
export class SearchPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly store = inject(FlightSearchStore);

  private readonly params = toSignal(this.route.queryParamMap, {
    initialValue: this.route.snapshot.queryParamMap,
  });

  private requestedKey: string | null = null;

  protected readonly seed = computed(() => formSeedFromParams(this.params()));
  protected readonly hasSearch = computed(() => criteriaFromParams(this.params()) !== null);

  constructor() {
    effect(() => {
      const criteria = criteriaFromParams(this.params());
      if (!criteria) {
        return;
      }

      const key = criteriaKey(criteria);
      const current = untracked(() => this.store.response()?.criteria);
      if ((current && sameCriteria(current, criteria)) || this.requestedKey === key) {
        this.requestedKey = key;
        return;
      }

      this.requestedKey = key;
      untracked(() => this.store.search(criteria));
    });
  }

  protected onSearch(criteria: SearchCriteria): void {
    const inUrl = criteriaFromParams(this.route.snapshot.queryParamMap);
    if (inUrl && sameCriteria(inUrl, criteria)) {
      const current = this.store.response()?.criteria;
      if (current && sameCriteria(current, criteria)) {
        return;
      }

      this.requestedKey = criteriaKey(criteria);
      this.store.search(criteria);
      return;
    }

    void this.router.navigate(['/search'], { queryParams: criteria });
  }
}
