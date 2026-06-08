import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { UsersService, UserUpdatePayload } from './users.service';
import { RolesService } from '../roles/roles.service';
import { OpenTabsService } from '../../open-tabs/open-tabs.service';

@Component({
  selector: 'app-user-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSnackBarModule
  ],
  templateUrl: './user-form.component.html',
  styleUrl: './user-form.component.scss'
})
export class UserFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly usersService = inject(UsersService);
  private readonly rolesService = inject(RolesService);
  private readonly openTabs = inject(OpenTabsService);
  private readonly snack = inject(MatSnackBar);

  readonly availableRoles = computed(() => this.rolesService.roles() ?? []);
  readonly editedId = signal<number | null>(null);
  readonly isEdit = computed(() => this.editedId() !== null);
  readonly submitting = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    login: ['', [Validators.required, Validators.minLength(3)]],
    name: ['', [Validators.required]],
    // W trybie edycji hasło zostaje opcjonalne — puste = bez zmian.
    password: ['', [Validators.minLength(6)]],
    roleIds: [[] as number[]]
  });

  ngOnInit(): void {
    if (this.rolesService.roles() === null) {
      this.rolesService.load().subscribe();
    }

    const idParam = this.route.snapshot.paramMap.get('id');
    if (idParam === null) {
      // Tryb tworzenia — hasło wymagane.
      this.form.controls.password.addValidators(Validators.required);
      this.form.controls.password.updateValueAndValidity();
      return;
    }

    const id = Number(idParam);
    if (Number.isNaN(id)) {
      this.error.set('Nieprawidłowy identyfikator użytkownika.');
      return;
    }

    this.editedId.set(id);
    this.loading.set(true);

    this.usersService.getById(id).subscribe({
      next: user => {
        this.loading.set(false);
        if (!user) {
          this.error.set('Nie znaleziono użytkownika.');
          return;
        }
        this.form.patchValue({
          login: user.login,
          name: user.name,
          password: '',
          roleIds: user.roleIds ?? []
        });
      },
      error: err => {
        this.loading.set(false);
        this.error.set(err?.error?.message ?? `Nie udało się pobrać użytkownika (${err?.status ?? '?'}).`);
      }
    });
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    const raw = this.form.getRawValue();
    const editedId = this.editedId();

    if (editedId === null) {
      this.usersService.create({
        login: raw.login,
        name: raw.name,
        password: raw.password,
        roleIds: raw.roleIds
      }).subscribe({
        next: () => this.onSuccess('Użytkownik utworzony.'),
        error: err => this.onFailure(err)
      });
      return;
    }

    const update: UserUpdatePayload = {
      login: raw.login,
      name: raw.name,
      roleIds: raw.roleIds
    };
    if (raw.password.length > 0) {
      update.password = raw.password;
    }

    this.usersService.update(editedId, update).subscribe({
      next: () => this.onSuccess('Użytkownik zaktualizowany.'),
      error: err => this.onFailure(err)
    });
  }

  cancel(): void {
    this.closeFormTab();
  }

  private onSuccess(message: string): void {
    this.submitting.set(false);
    this.snack.open(message, 'OK', { duration: 2500 });
    this.closeFormTab();
  }

  private onFailure(err: any): void {
    this.submitting.set(false);
    this.applyServerErrors(err);
  }

  private closeFormTab(): void {
    const currentRoute = this.router.url.split('?')[0];
    this.router.navigateByUrl('/users').then(() => {
      this.openTabs.close(currentRoute);
    });
  }

  private applyServerErrors(err: any): void {
    const validationErrors = err?.error?.errors as Array<{ field: string; message: string }> | undefined;

    if (validationErrors?.length) {
      for (const e of validationErrors) {
        const control = this.form.get(this.toCamel(e.field));
        if (control) {
          control.setErrors({ server: e.message });
          control.markAsTouched();
        }
      }
      this.error.set(err?.error?.message ?? 'Walidacja nie powiodła się.');
      return;
    }

    const fallback = this.isEdit()
      ? 'Nie udało się zaktualizować użytkownika'
      : 'Nie udało się utworzyć użytkownika';
    this.error.set(err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`);
  }

  private toCamel(field: string): string {
    return field ? field.charAt(0).toLowerCase() + field.slice(1) : field;
  }
}
