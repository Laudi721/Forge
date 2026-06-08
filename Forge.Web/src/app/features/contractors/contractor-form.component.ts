import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ContractorsService } from './contractors.service';
import { OpenTabsService } from '../../open-tabs/open-tabs.service';

@Component({
  selector: 'app-contractor-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSnackBarModule
  ],
  templateUrl: './contractor-form.component.html',
  styleUrl: './contractor-form.component.scss'
})
export class ContractorFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(ContractorsService);
  private readonly openTabs = inject(OpenTabsService);
  private readonly snack = inject(MatSnackBar);

  readonly editedId = signal<number | null>(null);
  readonly isEdit = computed(() => this.editedId() !== null);
  readonly submitting = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.maxLength(30)]],
    name: ['', [Validators.required, Validators.maxLength(200)]]
  });

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    const id = idParam === null ? null : Number(idParam);

    if (id !== null && Number.isNaN(id)) {
      this.error.set('Nieprawidłowy identyfikator kontrahenta.');
      return;
    }

    this.editedId.set(id);

    if (id === null) return;

    this.loading.set(true);
    this.service.getById(id).subscribe({
      next: contractor => {
        this.loading.set(false);
        if (!contractor) {
          this.error.set('Nie znaleziono kontrahenta o podanym identyfikatorze.');
          return;
        }
        this.form.patchValue({ code: contractor.code, name: contractor.name });
      },
      error: err => {
        this.loading.set(false);
        this.error.set(err?.error?.message ?? `Nie udało się pobrać kontrahenta (${err?.status ?? '?'}).`);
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

    const payload = this.form.getRawValue();
    const editedId = this.editedId();
    const request$ = editedId === null
      ? this.service.create(payload)
      : this.service.update(editedId, payload);

    request$.subscribe({
      next: () => {
        this.submitting.set(false);
        this.snack.open(
          editedId === null ? 'Kontrahent utworzony.' : 'Kontrahent zaktualizowany.',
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
    this.router.navigateByUrl('/contractors').then(() => {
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
      ? 'Nie udało się zaktualizować kontrahenta'
      : 'Nie udało się utworzyć kontrahenta';
    this.error.set(err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`);
  }

  private toCamel(field: string): string {
    return field ? field.charAt(0).toLowerCase() + field.slice(1) : field;
  }
}
