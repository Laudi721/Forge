import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, of, tap } from 'rxjs';
import { RealtimeService } from '../../realtime/realtime.service';

export interface OperationType {
  id: number;
  name: string;
}

export interface OperationTypeCreatePayload {
  name: string;
}

@Injectable({ providedIn: 'root' })
export class OperationTypesService {
  private readonly http = inject(HttpClient);
  private readonly realtime = inject(RealtimeService);
  private readonly apiUrl = '/api/operation-types';

  private readonly _items = signal<OperationType[] | null>(null);
  readonly items = this._items.asReadonly();

  // WorkStation pokazuje listę operacji — zmiana operacji może wpłynąć na cache stanowisk,
  // ale tu wystarczy nasłuchiwać samych "operationTypes".
  private readonly dependsOn = ['operationTypes'];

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

  load(force = false): Observable<OperationType[]> {
    const cached = this._items();
    if (!force && cached && !this.stale) {
      return of(cached);
    }
    return this.http.get<OperationType[]>(this.apiUrl).pipe(
      tap(data => {
        this._items.set(data);
        this.stale = false;
      })
    );
  }

  create(payload: OperationTypeCreatePayload): Observable<void> {
    return this.http.post<void>(this.apiUrl, payload).pipe(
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
