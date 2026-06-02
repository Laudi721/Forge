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
import { forkJoin } from 'rxjs';
import { ProductsService } from './products.service';
import { UnitsService } from '../units/units.service';
import { OpenTabsService } from '../../open-tabs/open-tabs.service';

@Component({
  selector: 'app-product-form',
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
  templateUrl: './product-form.component.html',
  styleUrl: './product-form.component.scss'
})
export class ProductFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(ProductsService);
  private readonly unitsService = inject(UnitsService);
  private readonly openTabs = inject(OpenTabsService);
  private readonly snack = inject(MatSnackBar);

  readonly editedId = signal<number | null>(null);
  readonly isEdit = computed(() => this.editedId() !== null);
  readonly submitting = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly availableUnits = computed(() => this.unitsService.items() ?? []);

  readonly form = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.maxLength(30)]],
    name: ['', [Validators.required, Validators.maxLength(100)]],
    unitId: this.fb.nonNullable.control<number | null>(null, Validators.required)
  });

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    const id = idParam === null ? null : Number(idParam);

    if (id !== null && Number.isNaN(id)) {
      this.error.set('Nieprawidłowy identyfikator produktu.');
      return;
    }

    this.editedId.set(id);
    this.loading.set(true);

    const units$ = this.unitsService.load();
    const product$ = id === null ? null : this.service.getById(id);

    if (product$) {
      forkJoin({ units: units$, product: product$ }).subscribe({
        next: ({ product }) => {
          this.loading.set(false);
          if (!product) {
            this.error.set('Nie znaleziono produktu o podanym identyfikatorze.');
            return;
          }
          this.form.patchValue({
            code: product.code,
            name: product.name,
            unitId: product.unit?.id ?? null
          });
        },
        error: err => {
          this.loading.set(false);
          this.error.set(err?.error?.message ?? `Nie udało się pobrać danych (${err?.status ?? '?'}).`);
        }
      });
    } else {
      units$.subscribe({
        next: () => this.loading.set(false),
        error: err => {
          this.loading.set(false);
          this.error.set(err?.error?.message ?? `Nie udało się pobrać jednostek (${err?.status ?? '?'}).`);
        }
      });
    }
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    const raw = this.form.getRawValue();
    const payload = {
      code: raw.code,
      name: raw.name,
      unitId: raw.unitId as number
    };
    const editedId = this.editedId();
    const request$ = editedId === null
      ? this.service.create(payload)
      : this.service.update(editedId, payload);

    request$.subscribe({
      next: () => {
        this.submitting.set(false);
        this.snack.open(
          editedId === null ? 'Produkt utworzony.' : 'Produkt zaktualizowany.',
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
    this.router.navigateByUrl('/products').then(() => {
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
      ? 'Nie udało się zaktualizować produktu'
      : 'Nie udało się utworzyć produktu';
    this.error.set(err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`);
  }

  private toCamel(field: string): string {
    return field ? field.charAt(0).toLowerCase() + field.slice(1) : field;
  }
}
