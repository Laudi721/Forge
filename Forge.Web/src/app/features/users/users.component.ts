import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { MatTableModule } from '@angular/material/table';
import { MatSortModule } from '@angular/material/sort';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { AuthService } from '../../auth/auth.service';
import { HasClaimDirective } from '../../auth/has-claim.directive';
import { User, UsersService } from './users.service';
import { FilterableSortableTable } from '../../shared/table/filterable-sortable-table';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [
    MatTableModule,
    MatSortModule,
    MatProgressSpinnerModule,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatTooltipModule,
    MatSnackBarModule,
    HasClaimDirective
  ],
  templateUrl: './users.component.html',
  styleUrl: './users.component.scss'
})
export class UsersComponent extends FilterableSortableTable<User> implements OnInit, OnDestroy {
  private readonly usersService = inject(UsersService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly snack = inject(MatSnackBar);

  protected readonly source = this.usersService.users;

  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly columns = ['id', 'login', 'name', 'roles', 'isArchive', 'actions'];
  private readonly currentUserId = computed(() => this.auth.currentUser()?.userId ?? null);

  ngOnInit(): void {
    this.usersService.setActive(true);
    if (this.usersService.users() === null) {
      this.fetch(false);
    }
  }

  ngOnDestroy(): void {
    this.usersService.setActive(false);
  }

  refresh(): void {
    this.fetch(true);
  }

  addUser(): void {
    this.router.navigateByUrl('/users/new');
  }

  editUser(user: User): void {
    this.router.navigateByUrl(`/users/${user.id}/edit`);
  }

  isSelf(user: User): boolean {
    return user.id === this.currentUserId();
  }

  toggleArchive(user: User): void {
    if (this.isSelf(user)) return;
    this.usersService.toggleArchive(user.id).subscribe({
      next: () => this.snack.open(
        user.isArchive ? 'Użytkownik przywrócony.' : 'Użytkownik zarchiwizowany.',
        'OK',
        { duration: 2500 }
      ),
      error: err => this.showError(err, 'Nie udało się zmienić statusu')
    });
  }

  deleteUser(user: User): void {
    if (this.isSelf(user)) return;
    const confirmed = window.confirm(`Czy na pewno usunąć użytkownika "${user.login}"? Operacja jest nieodwracalna.`);
    if (!confirmed) return;

    this.usersService.delete(user.id).subscribe({
      next: () => this.snack.open('Użytkownik usunięty.', 'OK', { duration: 2500 }),
      error: err => this.showError(err, 'Nie udało się usunąć')
    });
  }

  private fetch(force: boolean): void {
    this.loading.set(true);
    this.error.set(null);
    this.usersService.load(force).subscribe({
      next: () => this.loading.set(false),
      error: err => {
        this.error.set(`Nie udało się pobrać użytkowników (${err.status ?? '?'}).`);
        this.loading.set(false);
      }
    });
  }

  private showError(err: any, fallback: string): void {
    const msg = err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`;
    this.snack.open(msg, 'OK', { duration: 4000 });
  }


  protected matchesFilter(user: User, term: string): boolean {
    const status = user.isArchive ? 'archiwalny' : 'aktywny';
    return (
      String(user.id).includes(term) ||
      (user.name ?? '').toLowerCase().includes(term) ||
      (user.login ?? '').toLowerCase().includes(term) ||
      user.roles.join(', ').toLowerCase().includes(term) ||
      status.includes(term)
    );
  }

  protected override sortValue(user: User, property: string): string | number {
    if (property === 'roles') return user.roles.join(', ').toLowerCase();
    return super.sortValue(user, property);
  }
}
