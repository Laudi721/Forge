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
import { WorkStationsService } from './work-stations.service';
import { OperationTypesService } from '../operation-types/operation-types.service';
import { OpenTabsService } from '../../open-tabs/open-tabs.service';

@Component({
  selector: 'app-work-station-form',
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
  templateUrl: './work-station-form.component.html',
  styleUrl: './work-station-form.component.scss'
})
export class WorkStationFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(WorkStationsService);
  private readonly operationTypes = inject(OperationTypesService);
  private readonly openTabs = inject(OpenTabsService);
  private readonly snack = inject(MatSnackBar);

  readonly editedId = signal<number | null>(null);
  readonly isEdit = computed(() => this.editedId() !== null);
  readonly submitting = signal(false);
  readonly loading = signal(false);
  readonly loadingOps = signal(false);
  readonly error = signal<string | null>(null);

  readonly availableOperations = computed(() => this.operationTypes.items() ?? []);

  readonly form = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.maxLength(20)]],
    name: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    operationTypeIds: this.fb.nonNullable.control<number[]>([])
  });

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    const id = idParam === null ? null : Number(idParam);

    if (id !== null && Number.isNaN(id)) {
      this.error.set('Nieprawidłowy identyfikator stanowiska.');
      return;
    }

    this.editedId.set(id);
    this.loading.set(true);
    this.loadingOps.set(true);

    const ops$ = this.operationTypes.load();
    const station$ = id === null ? null : this.service.getById(id);

    if (station$) {
      forkJoin({ ops: ops$, station: station$ }).subscribe({
        next: ({ station }) => {
          this.loading.set(false);
          this.loadingOps.set(false);
          if (!station) {
            this.error.set('Nie znaleziono stanowiska o podanym identyfikatorze.');
            return;
          }
          this.form.patchValue({
            code: station.code,
            name: station.name,
            operationTypeIds: station.operationTypes.map(o => o.id)
          });
        },
        error: err => {
          this.loading.set(false);
          this.loadingOps.set(false);
          this.error.set(err?.error?.message ?? `Nie udało się pobrać danych (${err?.status ?? '?'}).`);
        }
      });
    } else {
      ops$.subscribe({
        next: () => {
          this.loading.set(false);
          this.loadingOps.set(false);
        },
        error: err => {
          this.loading.set(false);
          this.loadingOps.set(false);
          this.error.set(err?.error?.message ?? `Nie udało się pobrać typów operacji (${err?.status ?? '?'}).`);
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

    const payload = this.form.getRawValue();
    const editedId = this.editedId();
    const request$ = editedId === null
      ? this.service.create(payload)
      : this.service.update(editedId, payload);

    request$.subscribe({
      next: () => {
        this.submitting.set(false);
        this.snack.open(
          editedId === null ? 'Stanowisko utworzone.' : 'Stanowisko zaktualizowane.',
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
    this.router.navigateByUrl('/work-stations').then(() => {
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
      ? 'Nie udało się zaktualizować stanowiska'
      : 'Nie udało się utworzyć stanowiska';
    this.error.set(err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`);
  }

  private toCamel(field: string): string {
    return field ? field.charAt(0).toLowerCase() + field.slice(1) : field;
  }
}
