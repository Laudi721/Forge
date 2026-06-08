import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { DecimalPipe } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule } from '@angular/material/sort';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { FilterableSortableTable } from '../../shared/table/filterable-sortable-table';
import { HasClaimDirective } from '../../auth/has-claim.directive';
import { Technology, TechnologiesService } from './technologies.service';

@Component({
  selector: 'app-technologies',
  standalone: true,
  imports: [
    DecimalPipe,
    MatTableModule,
    MatSortModule,
    MatProgressSpinnerModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatSnackBarModule,
    HasClaimDirective
  ],
  templateUrl: './technologies.component.html',
  styleUrl: './technologies.component.scss'
})
export class TechnologiesComponent extends FilterableSortableTable<Technology> implements OnInit, OnDestroy {
  private readonly service = inject(TechnologiesService);
  private readonly router = inject(Router);
  private readonly snack = inject(MatSnackBar);

  protected readonly source = this.service.items;

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly expandedId = signal<number | null>(null);

  readonly columns = ['id', 'name', 'products', 'operationsCount', 'actions'];

  ngOnInit(): void {
    this.service.setActive(true);
    if (this.service.items() === null) {
      this.fetch(false);
    }
  }

  ngOnDestroy(): void {
    this.service.setActive(false);
  }

  refresh(): void {
    this.fetch(true);
  }

  add(): void {
    this.router.navigateByUrl('/technologies/new');
  }

  edit(item: Technology): void {
    this.router.navigateByUrl(`/technologies/${item.id}/edit`);
  }

  remove(item: Technology): void {
    const confirmed = window.confirm(`Czy na pewno usunąć technologię "${item.name}"? Operacja jest nieodwracalna.`);
    if (!confirmed) return;

    this.service.delete(item.id).subscribe({
      next: () => this.snack.open('Technologia usunięta.', 'OK', { duration: 2500 }),
      error: err => this.showError(err, 'Nie udało się usunąć technologii')
    });
  }

  toggle(item: Technology): void {
    this.expandedId.update(curr => (curr === item.id ? null : item.id));
  }

  isExpanded(item: Technology): boolean {
    return this.expandedId() === item.id;
  }

  productsLabel(item: Technology): string {
    return item.product?.name ?? '';
  }

  protected matchesFilter(item: Technology, term: string): boolean {
    if (String(item.id).includes(term)) return true;
    if ((item.name ?? '').toLowerCase().includes(term)) return true;
    if ((item.description ?? '').toLowerCase().includes(term)) return true;
    if (item.product &&
      ((item.product.name ?? '').toLowerCase().includes(term) ||
       (item.product.code ?? '').toLowerCase().includes(term))) return true;
    if ((item.operations ?? []).some(o =>
      (o.name ?? '').toLowerCase().includes(term) ||
      (o.operationType?.name ?? '').toLowerCase().includes(term))) return true;
    return false;
  }

  protected override sortValue(item: Technology, property: string): string | number {
    switch (property) {
      case 'products': return this.productsLabel(item).toLowerCase();
      case 'operationsCount': return item.operations?.length ?? 0;
      default: return super.sortValue(item, property);
    }
  }

  private fetch(force: boolean): void {
    this.loading.set(true);
    this.error.set(null);
    this.service.load(force).subscribe({
      next: () => this.loading.set(false),
      error: err => {
        this.error.set(`Nie udało się pobrać technologii (${err.status ?? '?'}).`);
        this.loading.set(false);
      }
    });
  }

  private showError(err: any, fallback: string): void {
    const msg = err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`;
    this.snack.open(msg, 'OK', { duration: 4000 });
  }
}
