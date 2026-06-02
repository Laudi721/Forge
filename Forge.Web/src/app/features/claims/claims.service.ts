import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, of, tap } from 'rxjs';

export interface ClaimDefinition {
  key: string;
  areaKey: string;
  area: string;
  action: string;
}

export interface ClaimsByArea {
  areaKey: string;
  area: string;
  items: ClaimDefinition[];
}

@Injectable({ providedIn: 'root' })
export class ClaimsService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api/claims';

  private readonly _groups = signal<ClaimsByArea[] | null>(null);
  readonly groups = this._groups.asReadonly();

  load(): Observable<ClaimsByArea[]> {
    const cached = this._groups();
    if (cached) return of(cached);
    return this.http.get<ClaimsByArea[]>(this.apiUrl).pipe(
      tap(data => this._groups.set(data ?? []))
    );
  }

  /** Mapuje klucze claimów na czytelne etykiety "Obszar - Akcja". */
  labelsFor(keys: string[]): string[] {
    const groups = this._groups();
    if (!groups) return keys;
    const lookup = new Map<string, string>();
    for (const g of groups) {
      for (const c of g.items) {
        lookup.set(c.key, `${g.area} - ${c.action}`);
      }
    }
    return keys.map(k => lookup.get(k) ?? k);
  }
}
