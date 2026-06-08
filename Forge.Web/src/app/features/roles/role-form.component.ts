import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { forkJoin } from 'rxjs';
import { RolesService } from './roles.service';
import { ClaimsByArea, ClaimsService } from '../claims/claims.service';
import { OpenTabsService } from '../../open-tabs/open-tabs.service';

@Component({
  selector: 'app-role-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatCheckboxModule,
    MatProgressSpinnerModule,
    MatSnackBarModule
  ],
  templateUrl: './role-form.component.html',
  styleUrl: './role-form.component.scss'
})
export class RoleFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly rolesService = inject(RolesService);
  private readonly claimsService = inject(ClaimsService);
  private readonly openTabs = inject(OpenTabsService);
  private readonly snack = inject(MatSnackBar);

  readonly editedId = signal<number | null>(null);
  readonly isEdit = computed(() => this.editedId() !== null);
  readonly submitting = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly claimGroups = signal<ClaimsByArea[]>([]);

  // Set kluczy zaznaczonych checkboxów — prostsze niż FormArray, łatwiej toggle'ować.
  private readonly _selected = signal<Set<string>>(new Set());
  readonly selected = this._selected.asReadonly();

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2)]]
  });

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    const id = idParam === null ? null : Number(idParam);

    if (id !== null && Number.isNaN(id)) {
      this.error.set('Nieprawidłowy identyfikator roli.');
      return;
    }

    this.editedId.set(id);
    this.loading.set(true);

    const claims$ = this.claimsService.load();
    const role$ = id === null ? null : this.rolesService.getById(id);

    if (role$) {
      forkJoin({ groups: claims$, role: role$ }).subscribe({
        next: ({ groups, role }) => {
          this.loading.set(false);
          this.claimGroups.set(groups);
          if (!role) {
            this.error.set('Nie znaleziono roli o podanym identyfikatorze.');
            return;
          }
          this.form.patchValue({ name: role.name });
          this._selected.set(new Set(role.claims));
        },
        error: err => {
          this.loading.set(false);
          this.error.set(err?.error?.message ?? `Nie udało się pobrać danych (${err?.status ?? '?'}).`);
        }
      });
    } else {
      claims$.subscribe({
        next: groups => {
          this.loading.set(false);
          this.claimGroups.set(groups);
        },
        error: err => {
          this.loading.set(false);
          this.error.set(err?.error?.message ?? `Nie udało się pobrać uprawnień (${err?.status ?? '?'}).`);
        }
      });
    }
  }

  isChecked(key: string): boolean {
    return this._selected().has(key);
  }

  toggleClaim(key: string, checked: boolean): void {
    const next = new Set(this._selected());
    if (checked) next.add(key); else next.delete(key);
    this._selected.set(next);
  }

  isAreaAllChecked(group: ClaimsByArea): boolean {
    return group.items.every(c => this._selected().has(c.key));
  }

  isAreaIndeterminate(group: ClaimsByArea): boolean {
    const checked = group.items.filter(c => this._selected().has(c.key)).length;
    return checked > 0 && checked < group.items.length;
  }

  toggleArea(group: ClaimsByArea, checked: boolean): void {
    const next = new Set(this._selected());
    for (const c of group.items) {
      if (checked) next.add(c.key); else next.delete(c.key);
    }
    this._selected.set(next);
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    const payload = {
      ...this.form.getRawValue(),
      claims: Array.from(this._selected())
    };
    const editedId = this.editedId();
    const request$ = editedId === null
      ? this.rolesService.create(payload)
      : this.rolesService.update(editedId, payload);

    request$.subscribe({
      next: () => {
        this.submitting.set(false);
        this.snack.open(
          editedId === null ? 'Rola utworzona.' : 'Rola zaktualizowana.',
          'OK',
          { duration: 2500 }
        );
        this.closeFormTab();
      },
      error: err => {
        this.submitting.set(false);
        this.applyServerErrors(err);
      }
    });
  }

  cancel(): void {
    this.closeFormTab();
  }

  private closeFormTab(): void {
    const currentRoute = this.router.url.split('?')[0];
    this.router.navigateByUrl('/roles').then(() => {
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
      ? 'Nie udało się zaktualizować roli'
      : 'Nie udało się utworzyć roli';
    this.error.set(err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`);
  }

  private toCamel(field: string): string {
    return field ? field.charAt(0).toLowerCase() + field.slice(1) : field;
  }
}
