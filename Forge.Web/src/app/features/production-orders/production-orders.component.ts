import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule } from '@angular/material/sort';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatChipsModule } from '@angular/material/chips';
import { MatExpansionModule } from '@angular/material/expansion';
import { FilterableSortableTable } from '../../shared/table/filterable-sortable-table';
import {
  ProductionOrder,
  ProductionOrderStatus,
  ProductionOrdersService
} from './production-orders.service';

@Component({
  selector: 'app-production-orders',
  standalone: true,
  imports: [
    DatePipe,
    DecimalPipe,
    MatTableModule,
    MatSortModule,
    MatProgressSpinnerModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatChipsModule,
    MatExpansionModule
  ],
  templateUrl: './production-orders.component.html',
  styleUrl: './production-orders.component.scss'
})
export class ProductionOrdersComponent extends FilterableSortableTable<ProductionOrder> implements OnInit {
  private readonly service = inject(ProductionOrdersService);
  private readonly router = inject(Router);

  protected readonly source = this.service.items;

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly expandedId = signal<number | null>(null);

  readonly columns = ['orderNumber', 'status', 'startDateTimeUtc', 'endDateTimeUtc', 'contractors', 'products', 'expand'];

  // Etykiety statusów w UI — trzymane w jednym miejscu, żeby łatwo było przetłumaczyć/zmienić.
  private readonly statusLabels: Record<ProductionOrderStatus, string> = {
    [ProductionOrderStatus.New]: 'Nowe',
    [ProductionOrderStatus.InProgress]: 'W trakcie',
    [ProductionOrderStatus.Completed]: 'Zakończone',
    [ProductionOrderStatus.Cancelled]: 'Anulowane',
    [ProductionOrderStatus.OnHold]: 'Wstrzymane'
  };

  ngOnInit(): void {
    if (this.service.items() === null) {
      this.fetch(false);
    }
  }

  refresh(): void {
    this.fetch(true);
  }

  add(): void {
    this.router.navigateByUrl('/production-orders/new');
  }

  toggle(item: ProductionOrder): void {
    this.expandedId.update(curr => (curr === item.id ? null : item.id));
  }

  isExpanded(item: ProductionOrder): boolean {
    return this.expandedId() === item.id;
  }

  statusLabel(status: ProductionOrderStatus): string {
    return this.statusLabels[status] ?? `#${status}`;
  }

  statusClass(status: ProductionOrderStatus): string {
    return `status status--${ProductionOrderStatus[status]?.toLowerCase() ?? 'unknown'}`;
  }

  contractorsLabel(item: ProductionOrder): string {
    return item.contractors.map(c => c.name).join(', ');
  }

  productsLabel(item: ProductionOrder): string {
    return item.productionOrderProducts
      .map(p => `${p.product.name} (${p.quantity} ${p.product.unit?.code ?? ''})`.trim())
      .join(', ');
  }

  protected matchesFilter(item: ProductionOrder, term: string): boolean {
    if ((item.orderNumber ?? '').toLowerCase().includes(term)) return true;
    if (this.statusLabel(item.status).toLowerCase().includes(term)) return true;
    if (item.contractors.some(c => c.name.toLowerCase().includes(term) || c.code.toLowerCase().includes(term))) return true;
    if (item.productionOrderProducts.some(p =>
      p.product.name.toLowerCase().includes(term) ||
      p.product.code.toLowerCase().includes(term))) return true;
    if (item.operations.some(o => o.name.toLowerCase().includes(term))) return true;
    return false;
  }

  protected override sortValue(item: ProductionOrder, property: string): string | number {
    switch (property) {
      case 'orderNumber': return (item.orderNumber ?? '').toLowerCase();
      case 'status': return this.statusLabel(item.status).toLowerCase();
      case 'startDateTimeUtc': return new Date(item.startDateTimeUtc).getTime();
      case 'endDateTimeUtc': return new Date(item.endDateTimeUtc).getTime();
      case 'contractors': return this.contractorsLabel(item).toLowerCase();
      case 'products': return this.productsLabel(item).toLowerCase();
      default: return super.sortValue(item, property);
    }
  }

  private fetch(force: boolean): void {
    this.loading.set(true);
    this.error.set(null);
    this.service.load(force).subscribe({
      next: () => this.loading.set(false),
      error: err => {
        this.error.set(`Nie udało się pobrać zleceń produkcyjnych (${err.status ?? '?'}).`);
        this.loading.set(false);
      }
    });
  }
}
