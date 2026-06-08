import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, of, tap } from 'rxjs';
import { Product } from '../products/products.service';
import { WorkStation } from '../work-stations/work-stations.service';

// Statusy zlecenia produkcyjnego — wartości zgodne z enum ProductionOrderStatus (byte, 1..5).
export enum ProductionOrderStatus {
  New = 1,
  InProgress = 2,
  Completed = 3,
  Cancelled = 4,
  OnHold = 5
}

export interface Contractor {
  id: number;
  name: string;
  code: string;
}

export interface OperationProduct {
  id: number;
  product: Product;
  quantity: number;
  isOutputProduct: boolean;
  productionRate: number;
}

export interface BlockProduct {
  id: number;
  product: Product;
  quantity: number;
  isOutputProduct: boolean;
}

export interface Block {
  id: number;
  startDateTimeUtc: string;
  endDateTimeUtc: string;
  workStation: WorkStation;
  blockProduct: BlockProduct[];
}

export interface Operation {
  id: number;
  name: string;
  startDateTimeUtc: string;
  endDateTimeUtc: string;
  operationProducts: OperationProduct[];
  workStation: WorkStation;
  nextOperations: Operation[];
  previousOperations: Operation[];
  blocks: Block[];
}

export interface ProductionOrderProduct {
  id: number;
  product: Product;
  quantity: number;
}

export interface ProductionOrder {
  id: number;
  orderNumber: string;
  contractors: Contractor[];
  productionOrderProducts: ProductionOrderProduct[];
  operations: Operation[];
  startDateTimeUtc: string;
  endDateTimeUtc: string;
  status: ProductionOrderStatus;
}

export interface ProductionOrderProductPayload {
  productId: number;
  quantity: number;
}

export interface ProductionOrderCreatePayload {
  orderNumber: string;
  startDateTimeUtc: string;
  endDateTimeUtc: string;
  contractorIds: number[];
  products: ProductionOrderProductPayload[];
}

@Injectable({ providedIn: 'root' })
export class ProductionOrdersService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api/production-orders';

  private readonly _items = signal<ProductionOrder[] | null>(null);
  readonly items = this._items.asReadonly();

  load(force = false): Observable<ProductionOrder[]> {
    const cached = this._items();
    if (!force && cached) {
      return of(cached);
    }
    return this.http.get<ProductionOrder[]>(this.apiUrl).pipe(
      tap(data => this._items.set(data))
    );
  }

  create(payload: ProductionOrderCreatePayload): Observable<void> {
    return this.http.post<void>(this.apiUrl, payload).pipe(
      tap(() => this._items.set(null))
    );
  }
}
