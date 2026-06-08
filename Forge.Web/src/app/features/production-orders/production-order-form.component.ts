import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatDividerModule } from '@angular/material/divider';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ProductsService } from '../products/products.service';
import { ContractorsService } from '../contractors/contractors.service';
import { ProductionOrdersService } from './production-orders.service';
import { OpenTabsService } from '../../open-tabs/open-tabs.service';

@Component({
  selector: 'app-production-order-form',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatSnackBarModule,
    MatDividerModule
  ],
  templateUrl: './production-order-form.component.html',
  styleUrl: './production-order-form.component.scss'
})
export class ProductionOrderFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly service = inject(ProductionOrdersService);
  private readonly productsService = inject(ProductsService);
  private readonly contractorsService = inject(ContractorsService);
  private readonly openTabs = inject(OpenTabsService);
  private readonly snack = inject(MatSnackBar);

  readonly submitting = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly availableProducts = computed(() => this.productsService.items() ?? []);
  readonly availableContractors = computed(() => this.contractorsService.items() ?? []);

  // Sekcja 1: dane podstawowe + dropdowny produktów i kontrahentów + okno czasowe.
  readonly form = this.fb.nonNullable.group({
    orderNumber: ['', [Validators.required, Validators.maxLength(50)]],
    contractorIds: this.fb.nonNullable.control<number[]>([], Validators.required),
    products: this.fb.nonNullable.array<ReturnType<ProductionOrderFormComponent['createProductRow']>>([]),
    startDateTimeUtc: ['', Validators.required],
    endDateTimeUtc: ['', Validators.required]
  }, { validators: c => {
    const start = c.get('startDateTimeUtc')?.value;
    const end = c.get('endDateTimeUtc')?.value;
    if (start && end && new Date(start).getTime() > new Date(end).getTime()) {
      return { dateRange: true };
    }
    return null;
  }});

  get productRows(): FormArray {
    return this.form.controls.products as FormArray;
  }

  ngOnInit(): void {
    this.loading.set(true);

    // Każdy load opakowany w catchError, żeby błąd jednego endpointu nie anulował
    // drugiego (forkJoin przerywa pozostałe strumienie przy pierwszym błędzie —
    // anulowany HTTP propaguje się do serwera jako TaskCanceledException).
    const products$ = this.productsService.load().pipe(
      catchError(err => {
        this.reportLoadError('produktów', err);
        return of([]);
      })
    );
    const contractors$ = this.contractorsService.load().pipe(
      catchError(err => {
        this.reportLoadError('kontrahentów', err);
        return of([]);
      })
    );

    forkJoin({ products: products$, contractors: contractors$ }).subscribe(() => {
      this.loading.set(false);
      if (this.productRows.length === 0) {
        this.addProductRow();
      }
    });
  }

  private reportLoadError(what: string, err: any): void {
    const msg = err?.error?.message ?? `Nie udało się pobrać ${what} (${err?.status ?? '?'}).`;
    // Komunikat akumulujemy — żeby przy braku jednego i drugiego endpointu user widział oba.
    this.error.update(curr => curr ? `${curr}\n${msg}` : msg);
  }

  createProductRow() {
    return this.fb.nonNullable.group({
      productId: this.fb.nonNullable.control<number | null>(null, Validators.required),
      quantity: this.fb.nonNullable.control<number | null>(null, [Validators.required, Validators.min(0.0001)])
    });
  }

  addProductRow(): void {
    this.productRows.push(this.createProductRow());
  }

  removeProductRow(index: number): void {
    this.productRows.removeAt(index);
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
      orderNumber: raw.orderNumber.trim(),
      contractorIds: raw.contractorIds,
      products: raw.products.map(p => ({
        productId: p.productId as number,
        quantity: p.quantity as number
      })),
      // <input type="datetime-local"> daje wartość lokalną bez strefy — konwertuję na ISO UTC.
      startDateTimeUtc: new Date(raw.startDateTimeUtc).toISOString(),
      endDateTimeUtc: new Date(raw.endDateTimeUtc).toISOString()
    };

    this.service.create(payload).subscribe({
      next: () => {
        this.submitting.set(false);
        this.snack.open('Zlecenie produkcyjne utworzone.', 'OK', { duration: 2500 });
        this.closeFormTab();
      },
      error: err => {
        this.submitting.set(false);
        this.error.set(err?.error?.message ?? `Nie udało się utworzyć zlecenia (${err?.status ?? '?'}).`);
      }
    });
  }

  cancel(): void {
    this.closeFormTab();
  }

  private closeFormTab(): void {
    const currentRoute = this.router.url.split('?')[0];
    this.router.navigateByUrl('/production-orders').then(() => {
      this.openTabs.close(currentRoute);
    });
  }
}
