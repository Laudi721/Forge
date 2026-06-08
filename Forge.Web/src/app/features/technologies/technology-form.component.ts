import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AbstractControl, FormArray, FormBuilder, FormControl, FormGroup, FormRecord, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatDividerModule } from '@angular/material/divider';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Subscription, forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ProductsService } from '../products/products.service';
import { OperationTypesService } from '../operation-types/operation-types.service';
import { WorkStation, WorkStationsService } from '../work-stations/work-stations.service';
import { Technology, TechnologiesService } from './technologies.service';
import { OpenTabsService } from '../../open-tabs/open-tabs.service';
import {
  EdgeEvent,
  NodeMovedEvent,
  OperationGraphNode,
  TechnologyOperationGraphComponent
} from './technology-operation-graph.component';

// Auto-layout dla nowo dodanych węzłów — przepływ "od góry do dołu",
// więc nowe operacje lądują w kolumnach idących pionowo. Przy >6 sztukach
// rozkładamy je na drugą i trzecią kolumnę, żeby nie spadały w nieskończoność.
const GRID_ROWS_PER_COLUMN = 6;
const GRID_COL_WIDTH = 240;
const GRID_ROW_HEIGHT = 110;
const GRID_OFFSET = 20;

function nextGridPosition(taken: number): { x: number; y: number } {
  const col = Math.floor(taken / GRID_ROWS_PER_COLUMN);
  const row = taken % GRID_ROWS_PER_COLUMN;
  return { x: GRID_OFFSET + col * GRID_COL_WIDTH, y: GRID_OFFSET + row * GRID_ROW_HEIGHT };
}

@Component({
  selector: 'app-technology-form',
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
    MatDividerModule,
    MatTooltipModule,
    TechnologyOperationGraphComponent
  ],
  templateUrl: './technology-form.component.html',
  styleUrl: './technology-form.component.scss'
})
export class TechnologyFormComponent implements OnInit, OnDestroy {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(TechnologiesService);
  private readonly productsService = inject(ProductsService);
  private readonly operationTypesService = inject(OperationTypesService);
  private readonly workStationsService = inject(WorkStationsService);
  private readonly openTabs = inject(OpenTabsService);
  private readonly snack = inject(MatSnackBar);

  readonly editedId = signal<number | null>(null);
  readonly isEdit = computed(() => this.editedId() !== null);
  readonly submitting = signal(false);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly availableProducts = computed(() => this.productsService.items() ?? []);
  readonly availableOperationTypes = computed(() => this.operationTypesService.items() ?? []);
  readonly availableWorkStations = computed(() => (this.workStationsService.items() ?? []).filter(w => !w.isArchive));

  // Stan grafu — pozycje i krawędzie. Łączymy z FormArray przez `clientId`
  // (jest dodatkową kontrolką wewnątrz każdego wiersza operacji).
  readonly operationNodes = signal<OperationGraphNode[]>([]);

  // Set clientId-ów operacji, które są aktualnie "zwinięte" w formularzu —
  // wtedy w karcie widać tylko nazwę i akcje, reszta pól jest ukryta.
  readonly collapsedOps = signal<Set<string>>(new Set<string>());

  // Komunikat o niezgodności: produkty wyjściowe operacji końcowych (bez następników)
  // nie pasują do produktów wybranych w danych podstawowych. `null` = wszystko OK.
  readonly terminalOutputError = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', Validators.maxLength(2000)],
    // Pojedynczy produkt technologii — front prezentuje to jako mat-select bez `multiple`,
    // a do payloadu serializujemy jako jednoelementową tablicę, żeby nie ruszać kontraktu BE.
    productId: this.fb.nonNullable.control<number | null>(null, Validators.required),
    operations: this.fb.nonNullable.array<ReturnType<TechnologyFormComponent['createOperationRow']>>([])
  });

  private operationsValueSub?: Subscription;
  private productIdsSub?: Subscription;

  // Ostatnio zaobserwowane outputProductId per operacja — używane przez
  // `propagateOutputChanges`, żeby przy zmianie outputu poprzednika podmienić
  // odpowiedni produkt w produktach wejściowych następników.
  private lastKnownOutputs = new Map<string, number | null>();

  get operationRows(): FormArray {
    return this.form.controls.operations as FormArray;
  }

  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    const id = idParam === null ? null : Number(idParam);

    if (id !== null && Number.isNaN(id)) {
      this.error.set('Nieprawidłowy identyfikator technologii.');
      return;
    }

    this.editedId.set(id);
    this.loading.set(true);

    const products$ = this.productsService.load().pipe(
      catchError(err => { this.reportLoadError('produktów', err); return of([]); })
    );
    const operationTypes$ = this.operationTypesService.load().pipe(
      catchError(err => { this.reportLoadError('typów operacji', err); return of([]); })
    );
    const workStations$ = this.workStationsService.load().pipe(
      catchError(err => { this.reportLoadError('stanowisk', err); return of([]); })
    );
    const technology$ = id === null
      ? of(undefined)
      : this.service.getById(id).pipe(
          catchError(err => { this.reportLoadError('technologii', err); return of(undefined); })
        );

    forkJoin({
      products: products$,
      operationTypes: operationTypes$,
      workStations: workStations$,
      technology: technology$
    }).subscribe(({ technology }) => {
      this.loading.set(false);

      if (id !== null) {
        if (!technology) {
          this.error.set('Nie znaleziono technologii o podanym identyfikatorze.');
          return;
        }
        this.patchFromTechnology(technology);
      } else if (this.operationRows.length === 0) {
        this.addOperationRow();
      }

      // Stan początkowy outputów łapiemy zanim podepniemy subskrypcję —
      // pierwszy valueChanges nie wystrzeli wtedy fałszywych "zmian".
      this.captureCurrentOutputs();
      this.refreshInputValidators();

      // Subskrypcja po patchu — przy każdej zmianie w sekcji operacji aktualizujemy
      // etykiety/tooltipy w grafie oraz propagujemy zmiany outputProductId w dół grafu.
      this.operationsValueSub = this.operationRows.valueChanges.subscribe(() => {
        this.propagateOutputChanges();
        // Po zmianie outputów poprzedników propagujemy ilości do pristine'owych
        // pól w następnikach — tknięte przez usera zostawiamy w spokoju.
        this.refreshDerivedInputQuantities();
        this.updateTerminalOutputError();
        this.syncNodeLabels();
      });
      // Zmiana produktu w "Danych podstawowych" też może uruchomić/uciszyć błąd.
      this.productIdsSub = this.form.controls.productId.valueChanges.subscribe(() => {
        this.updateTerminalOutputError();
      });
      this.refreshDerivedInputQuantities();
      this.updateTerminalOutputError();
      this.syncNodeLabels();
    });
  }

  ngOnDestroy(): void {
    this.operationsValueSub?.unsubscribe();
    this.productIdsSub?.unsubscribe();
  }

  createOperationRow() {
    const group = this.fb.nonNullable.group({
      // clientId — stabilny identyfikator wiersza, używany do wiązania z węzłem w grafie.
      clientId: [this.generateClientId()],
      name: ['', [Validators.required, Validators.maxLength(200)]],
      description: ['', Validators.maxLength(2000)],
      operationTypeId: this.fb.nonNullable.control<number | null>(null, Validators.required),
      productionRate: this.fb.nonNullable.control<number | null>(null, [Validators.required, Validators.min(0.0001)]),
      plannedUnitTimeSeconds: this.fb.nonNullable.control<number | null>(null, [Validators.required, Validators.min(0.0001)]),
      workStationIds: this.fb.nonNullable.control<number[]>([], Validators.required),
      // Produkt wyjściowy — zawsze wymagany. Determinuje produkty wejściowe
      // operacji następujących po tej w grafie.
      outputProductId: this.fb.nonNullable.control<number | null>(null, Validators.required),
      outputQuantity: this.fb.nonNullable.control<number | null>(null, [Validators.required, Validators.min(0.0001)]),
      // Produkty wejściowe — kontrolka zawsze edytowalna. Dla operacji bez poprzedników
      // walidator `required` jest dokładany w `refreshInputValidators`; dla operacji
      // z poprzednikami produkty z ich outputów są wstrzykiwane przy add/remove krawędzi
      // i przy zmianie outputu poprzednika, ale user może dorzucić własne i (świadomie)
      // usunąć dowolne.
      inputProductIds: this.fb.nonNullable.control<number[]>([]),
      // Ilości produktów wejściowych — FormRecord z kluczem = productId (string).
      // Synchronizowane z `inputProductIds`: każdy zaznaczony produkt ma odpowiadającą kontrolkę.
      inputQuantities: new FormRecord<FormControl<number | null>>({})
    });

    // Każda zmiana listy produktów wejściowych musi przebudować zestaw kontrolek ilości.
    // Auto-zmiany (addProductToInputs/removeProductFromInputs) używają emitEvent: false,
    // więc dodatkowo wołamy sync ręcznie z tych helperów.
    group.controls.inputProductIds.valueChanges.subscribe(ids => {
      this.syncInputQuantityControls(group.controls.inputQuantities, ids ?? []);
    });

    // Po zmianie typu operacji wyrzucamy z `workStationIds` stanowiska, które nie obsługują
    // już nowego typu — żeby zapis nie wysłał niezgodnych par typ↔stanowisko.
    group.controls.operationTypeId.valueChanges.subscribe(typeId => {
      this.dropIncompatibleStations(group, typeId);
    });

    return group;
  }

  /**
   * Stanowiska dostępne dla wybranego typu operacji — wycinamy te, które nie mają danego typu
   * na liście `operationTypes`. Gdy typ nie jest jeszcze wybrany, zwracamy pustą listę
   * (user widzi tooltip „Wybierz najpierw typ operacji").
   */
  workStationsForOperation(operationTypeId: number | null | undefined): WorkStation[] {
    if (operationTypeId == null) return [];
    return this.availableWorkStations()
      .filter(w => w.operationTypes?.some(t => t.id === operationTypeId));
  }

  private dropIncompatibleStations(row: FormGroup, operationTypeId: number | null): void {
    const compatible = new Set(this.workStationsForOperation(operationTypeId).map(w => w.id));
    const currentIds = (row.controls['workStationIds']?.value as number[]) ?? [];
    const filtered = currentIds.filter(id => compatible.has(id));
    if (filtered.length !== currentIds.length) {
      row.controls['workStationIds'].setValue(filtered);
    }
  }

  private syncInputQuantityControls(record: FormRecord<FormControl<number | null>>, ids: number[]): void {
    const wanted = new Set(ids.map(id => String(id)));
    for (const key of Object.keys(record.controls)) {
      if (!wanted.has(key)) record.removeControl(key);
    }
    for (const id of ids) {
      const key = String(id);
      if (!record.contains(key)) {
        record.addControl(key, this.fb.nonNullable.control<number | null>(null, [Validators.required, Validators.min(0.0001)]));
      }
    }
  }

  private syncInputQuantitiesForClient(clientId: string): void {
    const row = (this.operationRows.controls as FormGroup[])
      .find(r => r.controls['clientId']?.value === clientId);
    if (!row) return;
    const ids = (row.controls['inputProductIds']?.value as number[]) ?? [];
    const record = row.controls['inputQuantities'] as FormRecord<FormControl<number | null>>;
    this.syncInputQuantityControls(record, ids);
  }

  productLabel(productId: number): string {
    const p = this.availableProducts().find(pp => pp.id === productId);
    return p ? `${p.name} (${p.code})` : `#${productId}`;
  }

  inputQuantityControl(row: AbstractControl, productId: number): FormControl<number | null> | null {
    const record = (row as FormGroup).controls?.['inputQuantities'] as FormRecord<FormControl<number | null>> | undefined;
    return record?.controls[String(productId)] ?? null;
  }

  addOperationRow(): void {
    const row = this.createOperationRow();
    this.operationRows.push(row);

    const clientId = row.controls.clientId.value;
    const pos = nextGridPosition(this.operationNodes().length);
    this.operationNodes.update(nodes => [
      ...nodes,
      { clientId, label: '', x: pos.x, y: pos.y, previousIds: [] }
    ]);
    this.lastKnownOutputs.set(clientId, null);
    this.refreshInputValidators();
    this.updateTerminalOutputError();
  }

  removeOperationRow(index: number): void {
    const row = this.operationRows.at(index);
    const clientId = row?.value?.clientId as string | undefined;

    // Zanim mutujemy graf, sprawdź jakim produktem operacja zasila następników —
    // przy usunięciu trzeba ten produkt wyciąć z ich wejść (analogicznie do zrywania krawędzi),
    // chyba że któryś inny pozostały poprzednik nadal go produkuje.
    if (clientId) {
      const removedOutput = this.getOperationOutput(clientId);
      if (removedOutput != null) {
        const successors = this.findSuccessorClientIds(clientId);
        for (const succId of successors) {
          if (!this.isOutputStillProvided(succId, removedOutput, clientId)) {
            this.removeProductFromInputs(succId, removedOutput);
          }
        }
      }
    }

    this.operationRows.removeAt(index);

    if (!clientId) return;
    // Usuwamy też wszelkie krawędzie wskazujące na zniknięty węzeł i czyścimy stan zwinięcia.
    this.operationNodes.update(nodes => nodes
      .filter(n => n.clientId !== clientId)
      .map(n => ({ ...n, previousIds: n.previousIds.filter(id => id !== clientId) }))
    );
    this.collapsedOps.update(set => {
      if (!set.has(clientId)) return set;
      const next = new Set(set);
      next.delete(clientId);
      return next;
    });
    this.lastKnownOutputs.delete(clientId);
    // Po wyrzuceniu operacji jej następcy mogą stać się korzeniami — przelicz walidatory
    // oraz pristine'owe ilości (ktoś inny z poprzedników mógł zostać aktywnym źródłem).
    this.refreshInputValidators();
    this.refreshDerivedInputQuantities();
    this.updateTerminalOutputError();
  }

  toggleOperationCollapsed(clientId: string): void {
    this.collapsedOps.update(set => {
      const next = new Set(set);
      if (next.has(clientId)) next.delete(clientId);
      else next.add(clientId);
      return next;
    });
  }

  isOperationCollapsed(clientId: string): boolean {
    return this.collapsedOps().has(clientId);
  }

  // ---------- Handler'y eventów z grafu ----------

  onNodeMoved(e: NodeMovedEvent): void {
    this.operationNodes.update(nodes => nodes.map(n =>
      n.clientId === e.clientId ? { ...n, x: e.x, y: e.y } : n
    ));
  }

  onEdgeAdded(e: EdgeEvent): void {
    if (e.fromId === e.toId) return;
    const nodes = this.operationNodes();
    const target = nodes.find(n => n.clientId === e.toId);
    if (!target) return;
    if (target.previousIds.includes(e.fromId)) return; // duplikat
    if (this.wouldCreateCycle(e.fromId, e.toId)) {
      this.snack.open('Nie można utworzyć połączenia — powstałby cykl.', 'OK', { duration: 3000 });
      return;
    }
    this.operationNodes.update(list => list.map(n =>
      n.clientId === e.toId ? { ...n, previousIds: [...n.previousIds, e.fromId] } : n
    ));

    // Dorzucamy produkt wyjściowy poprzednika do produktów wejściowych następnika,
    // jeśli nie ma go już na liście. Nie nadpisujemy reszty — user mógł wcześniej
    // dorzucić własne produkty i te zostają nietknięte.
    const fromOutput = this.getOperationOutput(e.fromId);
    if (fromOutput != null) {
      this.addProductToInputs(e.toId, fromOutput);
    }
    this.refreshInputValidators();
    this.refreshDerivedInputQuantities();
    this.updateTerminalOutputError();
  }

  onEdgeRemoved(e: EdgeEvent): void {
    // Czytamy output poprzednika PRZED aktualizacją grafu — po niej `getOperationOutput`
    // nadal zwróci tę samą wartość (kontrolka nie znika), ale chcemy mieć stabilny snapshot
    // i jasno oddzielić "stan przed" od "stan po".
    const removedOutput = this.getOperationOutput(e.fromId);

    this.operationNodes.update(list => list.map(n =>
      n.clientId === e.toId ? { ...n, previousIds: n.previousIds.filter(id => id !== e.fromId) } : n
    ));

    // Usuwamy produkt z wejść tylko wtedy, gdy żaden inny pozostały poprzednik
    // też go nie produkuje — wtedy zerwana krawędź naprawdę go "zabiera".
    if (removedOutput != null && !this.isOutputStillProvided(e.toId, removedOutput, e.fromId)) {
      this.removeProductFromInputs(e.toId, removedOutput);
    }
    this.refreshInputValidators();
    this.refreshDerivedInputQuantities();
    this.updateTerminalOutputError();
  }

  // Operacja jest "korzeniem" (musi mieć ręcznie wybrane produkty wejściowe),
  // jeśli w grafie nie ma żadnego poprzednika.
  hasPredecessors(clientId: string | undefined | null): boolean {
    if (!clientId) return false;
    const node = this.operationNodes().find(n => n.clientId === clientId);
    return !!node && node.previousIds.length > 0;
  }

  /**
   * Czy dany produkt jest aktualnie "dziedziczony" do wejść operacji z któregoś
   * z jej poprzedników? Używane w template do zablokowania mat-option — disabled
   * opcja zostaje zaznaczona, ale user nie może jej odptaszyć (jedyna droga
   * usunięcia takiego produktu to zerwanie krawędzi w grafie).
   */
  isDerivedInput(clientId: string | undefined | null, productId: number): boolean {
    if (!clientId) return false;
    const node = this.operationNodes().find(n => n.clientId === clientId);
    if (!node || node.previousIds.length === 0) return false;
    return node.previousIds.some(predId => this.getOperationOutput(predId) === productId);
  }

  // ---------- Submit ----------

  submit(): void {
    if (this.submitting()) return;

    // Walidacja na poziomie pól — jeśli cokolwiek jest invalid, blokujemy zapis
    // i wołamy markAllAsTouched, żeby pokazać wszystkie błędy w UI.
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.snack.open(
        'Formularz zawiera błędy walidacji — popraw zaznaczone pola przed zapisem.',
        'OK',
        { duration: 4000 }
      );
      return;
    }

    // Reguła krzyżowa: produkty wyjściowe operacji końcowych muszą zgadzać się
    // z produktami wybranymi w danych podstawowych.
    this.updateTerminalOutputError();
    const mismatch = this.terminalOutputError();
    if (mismatch) {
      this.form.markAllAsTouched();
      this.snack.open(mismatch, 'OK', { duration: 4000 });
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    // getRawValue() — bierzemy też wartości z disabled-kontrolek (inputProductIds
    // operacji "nie-korzeniowych"), bo to też część payloadu, którą backend powinien dostać.
    const raw = this.form.getRawValue();
    const nodesById = new Map(this.operationNodes().map(n => [n.clientId, n]));

    const payload = {
      name: raw.name.trim(),
      description: raw.description.trim(),
      productId: raw.productId as number,
      operations: raw.operations.map(o => {
        const node = nodesById.get(o.clientId);
        return {
          // clientId + previousClientIds wysyłamy „na zapas" — backend dostanie cały graf,
          // jeśli rozszerzymy DTO o relacje poprzedników/następników; dziś po prostu zignoruje.
          clientId: o.clientId,
          previousClientIds: node?.previousIds ?? [],
          name: o.name.trim(),
          description: o.description.trim(),
          operationTypeId: o.operationTypeId as number,
          productionRate: o.productionRate as number,
          plannedUnitTimeSeconds: o.plannedUnitTimeSeconds as number,
          workStationIds: o.workStationIds,
          outputProductId: o.outputProductId as number,
          outputQuantity: o.outputQuantity as number,
          inputProductIds: o.inputProductIds ?? [],
          inputQuantities: (o.inputQuantities ?? {}) as Record<string, number>
        };
      })
    };

    const editedId = this.editedId();
    const request$ = editedId === null
      ? this.service.create(payload)
      : this.service.update(editedId, payload);

    request$.subscribe({
      next: () => {
        this.submitting.set(false);
        this.snack.open(
          editedId === null ? 'Technologia utworzona.' : 'Technologia zaktualizowana.',
          'OK',
          { duration: 2500 }
        );
        this.closeFormTab();
      },
      error: err => {
        this.submitting.set(false);
        const fallback = editedId === null
          ? 'Nie udało się utworzyć technologii'
          : 'Nie udało się zaktualizować technologii';
        this.error.set(err?.error?.message ?? `${fallback} (${err?.status ?? '?'}).`);
      }
    });
  }

  cancel(): void {
    this.closeFormTab();
  }

  // ---------- Internal helpers ----------

  private patchFromTechnology(t: Technology): void {
    this.form.patchValue({
      name: t.name ?? '',
      description: t.description ?? '',
      productId: t.productId ?? t.product?.id ?? null
    });

    // Czyścimy FormArray oraz węzły grafu — przy edycji budujemy je od nowa.
    while (this.operationRows.length > 0) {
      this.operationRows.removeAt(0);
    }
    this.operationNodes.set([]);

    // Najpierw budujemy mapę DB id → clientId, żeby w drugim przejściu rozwiązać
    // `predecessorIds` na `previousIds` (które używają clientId-ów, nie DB id-ów).
    const dbIdToClientId = new Map<number, string>();
    for (const op of t.operations ?? []) {
      dbIdToClientId.set(op.id, this.generateClientId());
    }

    const newNodes: OperationGraphNode[] = [];
    for (const op of t.operations ?? []) {
      const clientId = dbIdToClientId.get(op.id)!;
      const row = this.createOperationRow();
      row.controls.clientId.setValue(clientId);

      // Najpierw scalarne pola + lista produktów wejściowych — to triggeruje subskrypcję
      // inputProductIds.valueChanges, która dobudowuje kontrolki w `inputQuantities`.
      const inputProductIds = (op.inputs ?? []).map(i => i.productId);
      row.patchValue({
        name: op.name ?? '',
        description: op.description ?? '',
        operationTypeId: op.operationType?.id ?? null,
        productionRate: op.productionRate,
        plannedUnitTimeSeconds: op.plannedUnitTimeSeconds,
        workStationIds: (op.workStations ?? []).map(w => w.id),
        outputProductId: op.outputProductId ?? null,
        outputQuantity: op.outputQuantity ?? null,
        inputProductIds
      });

      // Dopiero teraz wpisujemy ilości — kontrolki już istnieją po patchu `inputProductIds`.
      // markAsDirty po setValue, żeby `refreshDerivedInputQuantities` nie nadpisało
      // świeżo wczytanej wartości outputQuantity-em poprzednika podczas edycji technologii.
      for (const input of op.inputs ?? []) {
        const ctrl = row.controls.inputQuantities.controls[String(input.productId)];
        if (!ctrl) continue;
        ctrl.setValue(input.quantity, { emitEvent: false });
        ctrl.markAsDirty();
      }

      this.operationRows.push(row);

      const pos = nextGridPosition(newNodes.length);
      const previousIds = (op.predecessorIds ?? [])
        .map(id => dbIdToClientId.get(id))
        .filter((id): id is string => !!id);
      newNodes.push({ clientId, label: op.name ?? '', x: pos.x, y: pos.y, previousIds });
    }
    this.operationNodes.set(newNodes);

    if (this.operationRows.length === 0) {
      this.addOperationRow();
    }
  }

  /**
   * Aktualizuje walidator `required` na `inputProductIds` w każdym wierszu w zależności
   * od tego, czy operacja ma poprzedników. Nie tyka wartości ani stanu enabled/disabled —
   * pole jest teraz zawsze edytowalne, a auto-wstrzykiwanie produktów dzieje się w
   * `onEdgeAdded/Removed`, `removeOperationRow` i `propagateOutputChanges`.
   */
  private refreshInputValidators(): void {
    const nodeByClient = new Map(this.operationNodes().map(n => [n.clientId, n]));

    for (const row of this.operationRows.controls as FormGroup[]) {
      const clientId = row.controls['clientId'].value as string;
      const node = nodeByClient.get(clientId);
      const inputs = row.controls['inputProductIds'];
      const hasPrev = !!node && node.previousIds.length > 0;

      // Upewniamy się, że pole jest aktywne — zostawiamy je takie nawet przy poprzednikach.
      if (inputs.disabled) inputs.enable({ emitEvent: false });

      if (hasPrev) {
        if (inputs.hasValidator(Validators.required)) {
          inputs.removeValidators(Validators.required);
          inputs.updateValueAndValidity({ emitEvent: false });
        }
      } else {
        if (!inputs.hasValidator(Validators.required)) {
          inputs.addValidators(Validators.required);
          inputs.updateValueAndValidity({ emitEvent: false });
        }
      }
    }
  }

  /**
   * Detekcja zmian outputProductId w operacjach i propagacja do produktów wejściowych
   * następników. Wywołane z subskrypcji valueChanges — wykrywa diff względem
   * `lastKnownOutputs` i dla każdej operacji, której output się zmienił:
   *   - stary produkt usuwa z wejść następników (jeśli żaden inny poprzednik go nie produkuje),
   *   - nowy produkt dorzuca do wejść następników (jeśli go tam nie ma).
   * Manualne dodatki/usunięcia usera między zdarzeniami zostają nienaruszone.
   */
  private propagateOutputChanges(): void {
    const newOutputs = this.snapshotOutputs();
    const changedOps: { clientId: string; oldOut: number | null; newOut: number | null }[] = [];

    for (const [clientId, newOut] of newOutputs) {
      const oldOut = this.lastKnownOutputs.has(clientId)
        ? (this.lastKnownOutputs.get(clientId) ?? null)
        : null;
      if (oldOut !== newOut) {
        changedOps.push({ clientId, oldOut, newOut });
      }
    }

    for (const { clientId, oldOut, newOut } of changedOps) {
      const successors = this.findSuccessorClientIds(clientId);
      for (const succId of successors) {
        if (oldOut != null && !this.isOutputStillProvided(succId, oldOut, clientId)) {
          this.removeProductFromInputs(succId, oldOut);
        }
        if (newOut != null) {
          this.addProductToInputs(succId, newOut);
        }
      }
    }

    this.lastKnownOutputs = newOutputs;
  }

  private captureCurrentOutputs(): void {
    this.lastKnownOutputs = this.snapshotOutputs();
  }

  private snapshotOutputs(): Map<string, number | null> {
    const out = new Map<string, number | null>();
    for (const row of this.operationRows.controls) {
      const v = row.value as { clientId: string; outputProductId: number | null };
      out.set(v.clientId, v.outputProductId ?? null);
    }
    return out;
  }

  private getOperationOutput(clientId: string): number | null {
    const row = (this.operationRows.controls as FormGroup[])
      .find(r => r.controls['clientId']?.value === clientId);
    return (row?.controls['outputProductId']?.value as number | null) ?? null;
  }

  private getOperationOutputQuantity(clientId: string): number | null {
    const row = (this.operationRows.controls as FormGroup[])
      .find(r => r.controls['clientId']?.value === clientId);
    const v = row?.controls['outputQuantity']?.value;
    return v == null || v === '' ? null : Number(v);
  }

  /**
   * Dla każdej kontrolki ilości produktu wejściowego:
   *  - jeżeli produkt jest dostarczany przez którąś z operacji poprzedzających
   *    (czyli `isDerivedInput`), wpisujemy ilość z outputQuantity poprzednika
   *    i blokujemy kontrolkę do edycji;
   *  - jeżeli produkt nie pochodzi z poprzednika, kontrolka jest odblokowana
   *    (user wpisuje ilość ręcznie).
   * Wszystko z `emitEvent: false` — nie chcemy zapętlać valueChanges.
   */
  /**
   * Sprawdza, czy produkty wyjściowe operacji końcowych (bez następników w grafie)
   * mieszczą się w zbiorze produktów technologii ("Dane podstawowe → Produkty").
   * Ustawia `terminalOutputError` na komunikat błędu lub `null`.
   *
   * Kontrola pomijana, gdy:
   *  - nie wybrano żadnego produktu w danych podstawowych,
   *  - nie ma operacji,
   *  - któraś operacja końcowa nie ma jeszcze ustawionego outputProductId
   *    (jest już oznaczana błędem `required` na poziomie pola).
   */
  private updateTerminalOutputError(): void {
    const nodes = this.operationNodes();
    const productId = this.form.controls.productId.value;

    if (productId == null || nodes.length === 0) {
      this.terminalOutputError.set(null);
      return;
    }

    // Operacja "końcowa" = brak następników (żaden inny węzeł nie ma jej w previousIds).
    const hasSuccessor = new Set<string>();
    for (const n of nodes) {
      for (const prev of n.previousIds) hasSuccessor.add(prev);
    }
    const terminals = nodes.filter(n => !hasSuccessor.has(n.clientId));
    if (terminals.length === 0) {
      this.terminalOutputError.set(null);
      return;
    }

    const mismatched: string[] = [];
    for (const t of terminals) {
      const out = this.getOperationOutput(t.clientId);
      if (out == null) continue; // brak outputu → już ma błąd `required` na polu
      if (out !== productId) {
        const row = (this.operationRows.controls as FormGroup[])
          .find(r => r.controls['clientId']?.value === t.clientId);
        const name = (row?.controls['name']?.value as string)?.trim() || '(bez nazwy)';
        mismatched.push(name);
      }
    }

    this.terminalOutputError.set(
      mismatched.length === 0
        ? null
        : `Produkt wyjściowy operacji końcowej nie pasuje do produktu wybranego w danych podstawowych: ${mismatched.join(', ')}.`
    );
  }

  private getInputsControl(clientId: string): FormGroup['controls'][string] | null {
    const row = (this.operationRows.controls as FormGroup[])
      .find(r => r.controls['clientId']?.value === clientId);
    return row?.controls['inputProductIds'] ?? null;
  }

  private findSuccessorClientIds(predecessorId: string): string[] {
    return this.operationNodes()
      .filter(n => n.previousIds.includes(predecessorId))
      .map(n => n.clientId);
  }

  private isOutputStillProvided(successorId: string, productId: number, excludingPredecessorId?: string): boolean {
    const node = this.operationNodes().find(n => n.clientId === successorId);
    if (!node) return false;
    return node.previousIds.some(p =>
      (excludingPredecessorId == null || p !== excludingPredecessorId) &&
      this.getOperationOutput(p) === productId);
  }

  private addProductToInputs(clientId: string, productId: number): void {
    const inputs = this.getInputsControl(clientId);
    if (!inputs) return;
    const arr = (inputs.value as number[]) ?? [];
    if (arr.includes(productId)) return;
    inputs.setValue([...arr, productId], { emitEvent: false });
    this.syncInputQuantitiesForClient(clientId);
    // Pierwsze zasilenie ilości robi `refreshDerivedInputQuantities` wywoływany z `onEdgeAdded`
    // i z subskrypcji valueChanges — nie duplikujemy logiki tu.
  }

  /**
   * Propaguje outputQuantity poprzedników do "dziedziczonych" kontrolek ilości.
   * Nadpisujemy TYLKO kontrolki w stanie `pristine` — czyli takie, których user
   * nie tknął ręcznie. Gdy user wpisze coś sam, kontrolka staje się `dirty`
   * i sync ją pomija, więc edycja zostaje zachowana.
   */
  private refreshDerivedInputQuantities(): void {
    const nodeByClient = new Map(this.operationNodes().map(n => [n.clientId, n]));
    for (const row of this.operationRows.controls as FormGroup[]) {
      const clientId = row.controls['clientId'].value as string;
      const node = nodeByClient.get(clientId);
      const record = row.controls['inputQuantities'] as FormRecord<FormControl<number | null>> | undefined;
      if (!record) continue;

      for (const [key, ctrl] of Object.entries(record.controls)) {
        const productId = Number(key);
        const derivingPredecessor = node?.previousIds
          .find(pid => this.getOperationOutput(pid) === productId);
        if (!derivingPredecessor) continue;
        if (!ctrl.pristine) continue; // user już edytował — szanujemy jego wartość

        const predQty = this.getOperationOutputQuantity(derivingPredecessor);
        if (ctrl.value !== predQty) {
          ctrl.setValue(predQty, { emitEvent: false });
        }
      }
    }
  }

  private removeProductFromInputs(clientId: string, productId: number): void {
    const inputs = this.getInputsControl(clientId);
    if (!inputs) return;
    const arr = (inputs.value as number[]) ?? [];
    if (!arr.includes(productId)) return;
    inputs.setValue(arr.filter(p => p !== productId), { emitEvent: false });
    this.syncInputQuantitiesForClient(clientId);
  }

  private syncNodeLabels(): void {
    const types = this.availableOperationTypes();
    const stations = this.availableWorkStations();
    const typeName = (id: number | null | undefined) => types.find(t => t.id === id)?.name;
    const stationLabel = (id: number) => {
      const w = stations.find(s => s.id === id);
      return w ? `${w.name} (${w.code})` : null;
    };

    const products = this.availableProducts();
    const productLabel = (id: number) => {
      const p = products.find(pp => pp.id === id);
      return p ? `${p.name} (${p.code})` : null;
    };

    const dataByClient = new Map<string, { label: string; tooltip: string }>();
    for (const row of this.operationRows.controls as FormGroup[]) {
      // Czytamy z `getRawValue` — chcemy też wartości disabled-kontrolek (inputProductIds
      // dla operacji z poprzednikami), żeby tooltip zawsze pokazywał aktualne produkty.
      const v = row.getRawValue() as {
        clientId: string;
        name: string;
        description: string;
        operationTypeId: number | null;
        productionRate: number | null;
        workStationIds: number[];
        outputProductId: number | null;
        inputProductIds: number[];
      };

      // Tooltip składamy z linijek — Material renderuje `\n` jako nowe linie
      // (mamy `white-space: pre-line` w stylach globalnych).
      const lines: string[] = [];
      lines.push(v.name?.trim() || 'Operacja');
      const t = typeName(v.operationTypeId);
      if (t) lines.push(`Typ: ${t}`);
      if (v.productionRate != null) lines.push(`Norma: ${v.productionRate}`);
      const ws = (v.workStationIds ?? [])
        .map(id => stationLabel(id))
        .filter((s): s is string => !!s);
      if (ws.length) lines.push(`Stanowiska: ${ws.join(', ')}`);
      const ins = (v.inputProductIds ?? [])
        .map(id => productLabel(id))
        .filter((s): s is string => !!s);
      if (ins.length) lines.push(`Wejście: ${ins.join(', ')}`);
      const outLabel = v.outputProductId != null ? productLabel(v.outputProductId) : null;
      if (outLabel) lines.push(`Wyjście: ${outLabel}`);
      if (v.description?.trim()) lines.push('', v.description.trim());

      dataByClient.set(v.clientId, { label: v.name ?? '', tooltip: lines.join('\n') });
    }

    this.operationNodes.update(nodes => nodes.map(n => {
      const data = dataByClient.get(n.clientId);
      if (!data) return n;
      const labelChanged = data.label !== n.label;
      const tooltipChanged = data.tooltip !== n.tooltip;
      return labelChanged || tooltipChanged ? { ...n, label: data.label, tooltip: data.tooltip } : n;
    }));
  }

  /**
   * Czy dodanie krawędzi `fromId -> toId` stworzyłoby cykl?
   * Liczone w kierunku zgodnym z kierunkiem zależności:
   * cykl powstaje, jeśli `fromId` jest już osiągalny z `toId`.
   */
  private wouldCreateCycle(fromId: string, toId: string): boolean {
    const nodes = this.operationNodes();
    // successors: dla węzła X — lista węzłów, które mają X w previousIds.
    const successors = new Map<string, string[]>();
    for (const n of nodes) {
      for (const prev of n.previousIds) {
        if (!successors.has(prev)) successors.set(prev, []);
        successors.get(prev)!.push(n.clientId);
      }
    }
    const visited = new Set<string>();
    const queue = [toId];
    while (queue.length > 0) {
      const curr = queue.shift()!;
      if (curr === fromId) return true;
      if (visited.has(curr)) continue;
      visited.add(curr);
      for (const next of successors.get(curr) ?? []) queue.push(next);
    }
    return false;
  }

  private generateClientId(): string {
    if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
      return crypto.randomUUID();
    }
    return 'op-' + Math.random().toString(36).slice(2) + Date.now().toString(36);
  }

  private closeFormTab(): void {
    const currentRoute = this.router.url.split('?')[0];
    this.router.navigateByUrl('/technologies').then(() => {
      this.openTabs.close(currentRoute);
    });
  }

  private reportLoadError(what: string, err: any): void {
    const msg = err?.error?.message ?? `Nie udało się pobrać ${what} (${err?.status ?? '?'}).`;
    this.error.update(curr => curr ? `${curr}\n${msg}` : msg);
  }
}
