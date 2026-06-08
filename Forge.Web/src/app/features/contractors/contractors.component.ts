import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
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
import { Contractor, ContractorsService } from './contractors.service';

@Component({
  selector: 'app-contractors',
  standalone: true,
  imports: [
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
  templateUrl: './contractors.component.html',
  styleUrl: './contractors.component.scss'
})
export class ContractorsComponent extends FilterableSortableTable<Contractor> implements OnInit, OnDestroy {
  private readonly service = inject(ContractorsService);
  private readonly router = inject(Router);
  private readonly snack = inject(MatSnackBar);

  protected readonly source = this.service.items;

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly columns = ['id', 'code', 'name', 'actions'];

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
    this.router.navigateByUrl('/contractors/new');
  }

  edit(item: Contractor): void {
    this.router.navigateByUrl(`/contractors/${item.id}/edit`);
  }

  remove(item: Contractor): void {
    const confirmed = window.confirm(`Czy na pewno usunąć kontrahenta "${item.name}"? Operacja jest nieodwracalna.`);
    if (!confirmed) return;

    this.service.delete(item.id).subscribe({
      next: () => this.snack.open('Kontrahent usunięty.', 'OK', { duration: 2500 }),
      error: err => this.showError(err, 'Nie udało się usunąć kontrahenta')
    });
  }

  protected matchesFilter(item: Contractor, term: string): boolean {
    return (
      String(item.id).includes(term) ||
      (item.code ?? '').toLowerCase().includes(term) ||
      (item.name ?? '').toLowerCase().includes(term)
    );
  }

  private fetch(force: boolean): void {
    this.loading.set(true);
    this.error.set(null);
    this.service.load(force).subscribe({
      next: () => this.loading.set(false),
      error: err => {
        this.error.set(`Nie udało się pobrać kontrahentów (${err.status ?? '?'}).`);
        this.loading.set(false);
      }
    });
  }

  private showError(err: any, fallback: string): void {
    const msg = err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`;
    this.snack.open(msg, 'OK', { duration: 4000 });
  }
}
