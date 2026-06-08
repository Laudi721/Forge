import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, map, of, tap } from 'rxjs';
import { RealtimeService } from '../../realtime/realtime.service';
import { OperationType } from '../operation-types/operation-types.service';

export interface WorkStation {
  id: number;
  name: string;
  code: string;
  isArchive: boolean;
  operationTypes: OperationType[];
}

export interface WorkStationCreatePayload {
  name: string;
  code: string;
  operationTypeIds: number[];
}

export interface WorkStationUpdatePayload {
  name: string;
  code: string;
  operationTypeIds: number[];
}

@Injectable({ providedIn: 'root' })
export class WorkStationsService {
  private readonly http = inject(HttpClient);
  private readonly realtime = inject(RealtimeService);
  private readonly apiUrl = '/api/work-stations';

  private readonly _items = signal<WorkStation[] | null>(null);
  readonly items = this._items.asReadonly();

  // Stanowiska projektują typy operacji — zmiana operacji unieważnia cache.
  private readonly dependsOn = ['workStations', 'operationTypes'];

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

  load(force = false): Observable<WorkStation[]> {
    const cached = this._items();
    if (!force && cached && !this.stale) {
      return of(cached);
    }
    return this.http.get<WorkStation[]>(this.apiUrl).pipe(
      tap(data => {
        this._items.set(data);
        this.stale = false;
      })
    );
  }

  /**
   * Pobiera jedno stanowisko. Najpierw z cache, w razie braku — ładuje listę.
   */
  getById(id: number): Observable<WorkStation | undefined> {
    const cached = this._items();
    if (cached) {
      return of(cached.find(w => w.id === id));
    }
    return this.load().pipe(map(list => list.find(w => w.id === id)));
  }

  create(payload: WorkStationCreatePayload): Observable<void> {
    return this.http.post<void>(this.apiUrl, payload).pipe(
      tap(() => this.handleChange())
    );
  }

  update(id: number, payload: WorkStationUpdatePayload): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${id}`, payload).pipe(
      tap(() => this.handleChange())
    );
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`).pipe(
      tap(() => this.handleChange())
    );
  }

  toggleArchive(id: number): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/archive/${id}`, {}).pipe(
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
