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
import { ClaimsService } from '../claims/claims.service';
import { Role, RolesService } from './roles.service';

@Component({
  selector: 'app-roles',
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
  templateUrl: './roles.component.html',
  styleUrl: './roles.component.scss'
})
export class RolesComponent extends FilterableSortableTable<Role> implements OnInit, OnDestroy {
  private readonly rolesService = inject(RolesService);
  private readonly claimsService = inject(ClaimsService);
  private readonly router = inject(Router);
  private readonly snack = inject(MatSnackBar);

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly columns = ['id', 'name', 'usersCount', 'claims', 'isArchive', 'actions'];

  protected readonly source = this.rolesService.roles;

  claimLabels(keys: string[]): string {
    return this.claimsService.labelsFor(keys).join(', ');
  }

  ngOnInit(): void {
    this.rolesService.setActive(true);
    this.claimsService.load().subscribe();
    if (this.rolesService.roles() === null) {
      this.fetch(false);
    }
  }

  ngOnDestroy(): void {
    this.rolesService.setActive(false);
  }

  refresh(): void {
    this.fetch(true);
  }

  addRole(): void {
    this.router.navigateByUrl('/roles/new');
  }

  editRole(role: Role): void {
    this.router.navigateByUrl(`/roles/${role.id}/edit`);
  }

  toggleArchive(role: Role): void {
    this.rolesService.toggleArchive(role.id).subscribe({
      next: () => this.snack.open(
        role.isArchive ? 'Rola przywrócona.' : 'Rola zarchiwizowana.',
        'OK',
        { duration: 2500 }
      ),
      error: err => this.showError(err, 'Nie udało się zmienić statusu roli')
    });
  }

  deleteRole(role: Role): void {
    const confirmed = window.confirm(`Czy na pewno usunąć rolę "${role.name}"? Operacja jest nieodwracalna.`);

    if (!confirmed) return;

    this.rolesService.delete(role.id).subscribe({
      next: () => this.snack.open('Rola usunięta.', 'OK', { duration: 2500 }),
      error: err => this.showError(err, 'Nie udało się usunąć roli')
    });
  }

  protected matchesFilter(role: Role, term: string): boolean {
    const status = role.isArchive ? 'archiwalna' : 'aktywna';
    return (
      String(role.id).includes(term) ||
      (role.name ?? '').toLowerCase().includes(term) ||
      String(role.usersCount).includes(term) ||
      this.claimLabels(role.claims ?? []).toLowerCase().includes(term) ||
      status.includes(term)
    );
  }

  protected override sortValue(role: Role, property: string): string | number {
    if (property === 'claims') return this.claimLabels(role.claims ?? []).toLowerCase();
    return super.sortValue(role, property);
  }

  private fetch(force: boolean): void {
    this.loading.set(true);
    this.error.set(null);
    this.rolesService.load(force).subscribe({
      next: () => this.loading.set(false),
      error: err => {
        this.error.set(`Nie udało się pobrać ról (${err.status ?? '?'}).`);
        this.loading.set(false);
      }
    });
  }

  private showError(err: any, fallback: string): void {
    const msg = err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`;
    this.snack.open(msg, 'OK', { duration: 4000 });
  }
}
