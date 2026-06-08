import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, map, of, tap } from 'rxjs';
import { RealtimeService } from '../../realtime/realtime.service';
import { Product } from '../products/products.service';
import { OperationType } from '../operation-types/operation-types.service';
import { WorkStation } from '../work-stations/work-stations.service';

// Pozycja "produkt wejściowy" operacji — odpowiednik OperationTechnologyInputDto.
export interface OperationTechnologyInputItem {
  productId: number;
  product: Product;
  quantity: number;
}

// Operacja technologii — odpowiednik OperationTechnologyDto.
export interface OperationTechnology {
  id: number;
  name: string;
  description: string;
  operationType: OperationType;
  productionRate: number;
  plannedUnitTimeSeconds: number;
  outputProductId: number | null;
  outputProduct: Product | null;
  outputQuantity: number | null;
  inputs: OperationTechnologyInputItem[];
  workStations: WorkStation[];
  // ID-y operacji poprzedzających w grafie technologii (z bazy danych).
  predecessorIds: number[];
}

// Technologia — odpowiednik TechnologyDto.
export interface Technology {
  id: number;
  name: string;
  description: string;
  productId: number;
  product: Product;
  operations: OperationTechnology[];
}

export interface OperationTechnologyPayload {
  name: string;
  description: string;
  operationTypeId: number;
  productionRate: number;
  // Planowany czas produkcji jednej jednostki produktu wyjściowego, w sekundach.
  plannedUnitTimeSeconds: number;
  workStationIds: number[];
  // Wewnętrzny ID wiersza + relacja poprzedników w grafie technologii.
  // Backend dziś ich nie wymaga (zignoruje), ale front trzyma cały graf
  // i wysyła go razem z operacjami, gdy DTO zostanie rozszerzone.
  clientId?: string;
  previousClientIds?: string[];
  // Produkt wyjściowy operacji (zawsze wymagany na froncie) oraz produkty wejściowe.
  // Dla operacji bez poprzedników inputProductIds są wybierane ręcznie; w pozostałych
  // przypadkach front ustawia je automatycznie jako sumę outputProductId poprzedników.
  outputProductId?: number | null;
  outputQuantity?: number | null;
  inputProductIds?: number[];
  // Klucz = productId (string), wartość = ilość (decimal).
  // Front trzyma jedną kontrolkę ilości na każdy produkt z `inputProductIds`.
  inputQuantities?: Record<string, number>;
}

export interface TechnologyCreatePayload {
  name: string;
  description: string;
  productId: number;
  operations: OperationTechnologyPayload[];
}

export interface TechnologyUpdatePayload extends TechnologyCreatePayload { }

@Injectable({ providedIn: 'root' })
export class TechnologiesService {
  private readonly http = inject(HttpClient);
  private readonly realtime = inject(RealtimeService);
  private readonly apiUrl = '/api/technologies';

  private readonly _items = signal<Technology[] | null>(null);
  readonly items = this._items.asReadonly();

  // Technologia odwołuje się do produktów, typów operacji i stanowisk — zmiana któregokolwiek
  // ze słowników może wpłynąć na widoczne tu nazwy/kody, więc unieważniamy cache.
  private readonly dependsOn = ['technologies', 'products', 'operationTypes', 'workStations'];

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

  load(force = false): Observable<Technology[]> {
    const cached = this._items();
    if (!force && cached && !this.stale) {
      return of(cached);
    }
    return this.http.get<Technology[]>(this.apiUrl).pipe(
      tap(data => {
        this._items.set(data);
        this.stale = false;
      })
    );
  }

  getById(id: number): Observable<Technology | undefined> {
    const cached = this._items();
    if (cached) {
      return of(cached.find(t => t.id === id));
    }
    return this.load().pipe(map(list => list.find(t => t.id === id)));
  }

  create(payload: TechnologyCreatePayload): Observable<void> {
    return this.http.post<void>(this.apiUrl, payload).pipe(
      tap(() => this.handleChange())
    );
  }

  update(id: number, payload: TechnologyUpdatePayload): Observable<void> {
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
