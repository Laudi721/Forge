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
import { WorkStation, WorkStationsService } from './work-stations.service';

@Component({
  selector: 'app-work-stations',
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
  templateUrl: './work-stations.component.html',
  styleUrl: './work-stations.component.scss'
})
export class WorkStationsComponent extends FilterableSortableTable<WorkStation> implements OnInit, OnDestroy {
  private readonly service = inject(WorkStationsService);
  private readonly router = inject(Router);
  private readonly snack = inject(MatSnackBar);

  protected readonly source = this.service.items;

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly columns = ['id', 'code', 'name', 'operationTypes', 'isArchive', 'actions'];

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
    this.router.navigateByUrl('/work-stations/new');
  }

  edit(item: WorkStation): void {
    this.router.navigateByUrl(`/work-stations/${item.id}/edit`);
  }

  toggleArchive(item: WorkStation): void {
    this.service.toggleArchive(item.id).subscribe({
      next: () => this.snack.open(
        item.isArchive ? 'Stanowisko przywrócone.' : 'Stanowisko zarchiwizowane.',
        'OK',
        { duration: 2500 }
      ),
      error: err => this.showError(err, 'Nie udało się zmienić statusu stanowiska')
    });
  }

  namesOf(ops: { name: string }[]): string {
    return (ops ?? []).map(o => o.name).join(', ');
  }

  remove(item: WorkStation): void {
    const confirmed = window.confirm(`Czy na pewno usunąć stanowisko "${item.name}"? Operacja jest nieodwracalna.`);
    if (!confirmed) return;

    this.service.delete(item.id).subscribe({
      next: () => this.snack.open('Stanowisko usunięte.', 'OK', { duration: 2500 }),
      error: err => this.showError(err, 'Nie udało się usunąć stanowiska')
    });
  }

  protected matchesFilter(item: WorkStation, term: string): boolean {
    const status = item.isArchive ? 'archiwalne' : 'aktywne';
    return (
      String(item.id).includes(term) ||
      (item.code ?? '').toLowerCase().includes(term) ||
      (item.name ?? '').toLowerCase().includes(term) ||
      (item.operationTypes ?? []).map(o => o.name).join(', ').toLowerCase().includes(term) ||
      status.includes(term)
    );
  }

  protected override sortValue(item: WorkStation, property: string): string | number {
    if (property === 'operationTypes') {
      return (item.operationTypes ?? []).map(o => o.name).join(', ').toLowerCase();
    }
    return super.sortValue(item, property);
  }

  private fetch(force: boolean): void {
    this.loading.set(true);
    this.error.set(null);
    this.service.load(force).subscribe({
      next: () => this.loading.set(false),
      error: err => {
        this.error.set(`Nie udało się pobrać stanowisk (${err.status ?? '?'}).`);
        this.loading.set(false);
      }
    });
  }

  private showError(err: any, fallback: string): void {
    const msg = err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`;
    this.snack.open(msg, 'OK', { duration: 4000 });
  }
}
