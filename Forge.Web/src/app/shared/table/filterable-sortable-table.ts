import { Directive, Signal, effect, viewChild } from '@angular/core';
import { MatSort } from '@angular/material/sort';
import { MatTableDataSource } from '@angular/material/table';

/**
 * Bazowa klasa dla tabel z filtrowaniem i sortowaniem.
 * Podklasa dostarcza:
 *  - `source` — signal z danymi (np. z serwisu),
 *  - `matchesFilter(item, term)` — predykat filtra (term jest już trim+lowercase),
 *  - opcjonalnie nadpisuje `sortValue(item, property)` dla niestandardowego porządku.
 *
 * Szablon musi zawierać `matSort` na tabeli i `[dataSource]="dataSource"`.
 */
@Directive()
export abstract class FilterableSortableTable<T> {
  readonly dataSource = new MatTableDataSource<T>([]);
  private readonly sort = viewChild(MatSort);

  protected abstract readonly source: Signal<readonly T[] | null | undefined>;

  constructor() {
    this.dataSource.filterPredicate = (item, filter) => {
      const term = filter.trim().toLowerCase();
      return term ? this.matchesFilter(item, term) : true;
    };

    this.dataSource.sortingDataAccessor = (item, property) =>
      this.sortValue(item as T, property);

    effect(() => {
      const data = this.source();
      this.dataSource.data = data ? [...data] : [];
    });

    effect(() => {
      const sort = this.sort();
      if (sort) {
        this.dataSource.sort = sort;
      }
    });
  }

  applyFilter(event: Event): void {
    this.dataSource.filter = (event.target as HTMLInputElement).value;
  }

  protected abstract matchesFilter(item: T, term: string): boolean;

  protected sortValue(item: T, property: string): string | number {
    const value = (item as Record<string, unknown>)[property];
    if (typeof value === 'string') return value.toLowerCase();
    if (typeof value === 'number') return value;
    if (typeof value === 'boolean') return value ? 1 : 0;
    return String(value ?? '');
  }
}
