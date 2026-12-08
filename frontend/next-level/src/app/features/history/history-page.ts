import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { CATEGORIES, Completion, HistoryQuery, HistorySort, Paged, QuestCategory, STAT_NAMES } from '../../core/models';
import { LocalDatePipe } from '../../shared/local-date.pipe';

type HistoryState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'ready'; page: Paged<Completion> };

const SORTS: { value: HistorySort; label: string }[] = [
  { value: 'DateDesc', label: 'Newest first' },
  { value: 'DateAsc', label: 'Oldest first' },
  { value: 'XpDesc', label: 'Most XP' },
  { value: 'XpAsc', label: 'Least XP' },
];
const PAGE_SIZES = [10, 20, 50];

/** Reads the query from the URL, so filters and the page survive a refresh and the back button. */
export function parseQuery(params: ParamMap): HistoryQuery {
  const take = Number(params.get('take'));
  const skip = Number(params.get('skip'));
  const sort = params.get('sort') as HistorySort | null;
  const category = params.get('category') as QuestCategory | null;
  return {
    take: PAGE_SIZES.includes(take) ? take : 20,
    skip: Number.isInteger(skip) && skip > 0 ? skip : 0,
    sort: SORTS.some((s) => s.value === sort) ? sort! : 'DateDesc',
    category: category && CATEGORIES.includes(category) ? category : null,
    from: params.get('from'),
    to: params.get('to'),
  };
}

@Component({
  selector: 'app-history-page',
  imports: [LocalDatePipe],
  templateUrl: './history-page.html',
  styleUrl: './history-page.css',
})
export class HistoryPage {
  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly categories = CATEGORIES;
  protected readonly statNames = STAT_NAMES;
  protected readonly sorts = SORTS;
  protected readonly pageSizes = PAGE_SIZES;

  protected readonly query = toSignal(this.route.queryParamMap.pipe(map(parseQuery)), {
    initialValue: parseQuery(this.route.snapshot.queryParamMap),
  });

  // Every URL change -> one API call; switchMap cancels a slower previous request.
  protected readonly state = toSignal(
    this.route.queryParamMap.pipe(
      map(parseQuery),
      switchMap((query) =>
        this.api.history(query).pipe(
          map((page): HistoryState => ({ status: 'ready', page })),
          catchError((err: unknown) => of<HistoryState>({ status: 'error', message: errorMessage(err, 'Could not load history.') })),
          startWith<HistoryState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as HistoryState },
  );

  protected readonly range = computed(() => {
    const state = this.state();
    if (state.status !== 'ready' || state.page.totalCount === 0) return null;
    const { skip, take, totalCount } = state.page;
    return { first: skip + 1, last: Math.min(skip + take, totalCount), total: totalCount };
  });

  protected readonly hasFilters = computed(() => {
    const q = this.query();
    return q.category !== null || q.from !== null || q.to !== null;
  });

  setFilter(name: 'category' | 'from' | 'to' | 'sort' | 'take', event: Event): void {
    const value = (event.target as HTMLInputElement | HTMLSelectElement).value || null;
    // Changing a filter goes back to the first page.
    void this.router.navigate([], { queryParams: { [name]: value, skip: null }, queryParamsHandling: 'merge' });
  }

  page(direction: 1 | -1): void {
    const q = this.query();
    const skip = Math.max(0, q.skip + direction * q.take);
    void this.router.navigate([], { queryParams: { skip: skip || null }, queryParamsHandling: 'merge' });
  }

  clearFilters(): void {
    void this.router.navigate([], { queryParams: {} });
  }
}
