import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, map, of, tap } from 'rxjs';
import { RealtimeService } from '../../realtime/realtime.service';
import { Unit } from '../units/units.service';

export interface Product {
  id: number;
  name: string;
  code: string;
  unit: Unit;
}

export interface ProductCreatePayload {
  name: string;
  code: string;
  unitId: number;
}

export interface ProductUpdatePayload {
  name: string;
  code: string;
  unitId: number;
}

@Injectable({ providedIn: 'root' })
export class ProductsService {
  private readonly http = inject(HttpClient);
  private readonly realtime = inject(RealtimeService);
  private readonly apiUrl = '/api/products';

  private readonly _items = signal<Product[] | null>(null);
  readonly items = this._items.asReadonly();

  // Produkty projektują nazwę jednostki — zmiana jednostek unieważnia cache.
  private readonly dependsOn = ['products', 'units'];

  private active = false;
  private stale = false;

  constructor() {
    this.realtime.on(this.dependsOn, () => this.handleChange());
    this.realtime.reconnected$.subscribe(() => this.handleChange());
  }

  setActive(value: boolean): void {
    this.active = value;
    if (value && this.stale && this._items() !== null) {
      this.refetch();
    }
  }

  load(force = false): Observable<Product[]> {
    const cached = this._items();
    if (!force && cached && !this.stale) {
      return of(cached);
    }
    return this.http.get<Product[]>(this.apiUrl).pipe(
      tap(data => {
        this._items.set(data);
        this.stale = false;
      })
    );
  }

  getById(id: number): Observable<Product | undefined> {
    const cached = this._items();
    if (cached) {
      return of(cached.find(p => p.id === id));
    }
    return this.load().pipe(map(list => list.find(p => p.id === id)));
  }

  create(payload: ProductCreatePayload): Observable<void> {
    return this.http.post<void>(this.apiUrl, payload).pipe(
      tap(() => this.handleChange())
    );
  }

  update(id: number, payload: ProductUpdatePayload): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}`, payload).pipe(
      tap(() => this.handleChange())
    );
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`).pipe(
      tap(() => this.handleChange())
    );
  }

  private handleChange(): void {
    this.stale = true;
    if (this.active) {
      this.refetch();
    }
  }

  private refetch(): void {
    this.load(true).subscribe({
      error: () => this._items.set(null)
    });
  }
}
