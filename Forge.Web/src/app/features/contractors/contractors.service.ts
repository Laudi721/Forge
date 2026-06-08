import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, map, of, tap } from 'rxjs';
import { RealtimeService } from '../../realtime/realtime.service';

export interface Contractor {
  id: number;
  name: string;
  code: string;
}

export interface ContractorCreatePayload {
  name: string;
  code: string;
}

export interface ContractorUpdatePayload {
  name: string;
  code: string;
}

@Injectable({ providedIn: 'root' })
export class ContractorsService {
  private readonly http = inject(HttpClient);
  private readonly realtime = inject(RealtimeService);
  private readonly apiUrl = '/api/contractors';

  private readonly _items = signal<Contractor[] | null>(null);
  readonly items = this._items.asReadonly();

  private readonly dependsOn = ['contractors'];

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

  load(force = false): Observable<Contractor[]> {
    const cached = this._items();
    if (!force && cached && !this.stale) {
      return of(cached);
    }
    return this.http.get<Contractor[]>(this.apiUrl).pipe(
      tap(data => {
        this._items.set(data);
        this.stale = false;
      })
    );
  }

  getById(id: number): Observable<Contractor | undefined> {
    const cached = this._items();
    if (cached) {
      return of(cached.find(c => c.id === id));
    }
    return this.load().pipe(map(list => list.find(c => c.id === id)));
  }

  create(payload: ContractorCreatePayload): Observable<void> {
    return this.http.post<void>(this.apiUrl, payload).pipe(
      tap(() => this.handleChange())
    );
  }

  update(id: number, payload: ContractorUpdatePayload): Observable<void> {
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
