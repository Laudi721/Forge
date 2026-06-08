import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  EventEmitter,
  HostListener,
  Input,
  Output,
  computed,
  inject,
  signal
} from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';

/**
 * Węzeł grafu operacji w technologii.
 * `previousIds` mówi, które operacje muszą się zakończyć przed tą — tj. krawędź
 * idzie `previousId -> clientId`. Pozycje (`x`, `y`) są w lokalnym układzie
 * kontenera grafu (px), żeby SVG i divy z węzłami żyły w tej samej geometrii.
 */
export interface OperationGraphNode {
  clientId: string;
  label: string;
  x: number;
  y: number;
  previousIds: string[];
  // Wielolinijkowy opis pokazywany w tooltipie kafelka (typ operacji, norma, stanowiska).
  tooltip?: string;
}

export interface NodeMovedEvent {
  clientId: string;
  x: number;
  y: number;
}

export interface EdgeEvent {
  fromId: string;
  toId: string;
}

interface Point {
  x: number;
  y: number;
}

const NODE_WIDTH = 200;
const NODE_HEIGHT = 60;
const HANDLE_RADIUS = 7;

@Component({
  selector: 'app-technology-operation-graph',
  standalone: true,
  imports: [MatIconModule, MatTooltipModule],
  templateUrl: './technology-operation-graph.component.html',
  styleUrl: './technology-operation-graph.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TechnologyOperationGraphComponent {
  private readonly host = inject(ElementRef<HTMLElement>);

  private _nodes: OperationGraphNode[] = [];
  readonly nodesSignal = signal<OperationGraphNode[]>([]);

  // Wystawia ten sam input jako property setter — komponent rodzic woła `[nodes]="..."`
  // i każda zmiana po stronie rodzica trafia do wewnętrznego signala.
  @Input({ required: true }) set nodes(value: OperationGraphNode[]) {
    this._nodes = value ?? [];
    this.nodesSignal.set(this._nodes);
  }

  @Output() readonly nodeMoved = new EventEmitter<NodeMovedEvent>();
  @Output() readonly edgeAdded = new EventEmitter<EdgeEvent>();
  @Output() readonly edgeRemoved = new EventEmitter<EdgeEvent>();

  // Aktualnie przeciągany węzeł — przechowujemy offset chwytu od (x, y) węzła,
  // żeby ruch myszką nie „szarpał" pozycji do kursora.
  private dragging: { clientId: string; offsetX: number; offsetY: number } | null = null;

  // Podczas rysowania krawędzi — startujemy z węzła źródłowego, śledzimy kursor,
  // a `pendingTarget` jest podświetlany, jeśli kursor wszedł na inny węzeł.
  readonly connectingFrom = signal<string | null>(null);
  readonly pointerXY = signal<Point | null>(null);
  readonly hoveredTarget = signal<string | null>(null);

  // Krawędź z podświetlonym przyciskiem usunięcia (na hover).
  readonly hoveredEdgeKey = signal<string | null>(null);

  readonly edges = computed(() => {
    const list: { fromId: string; toId: string; key: string }[] = [];
    for (const n of this.nodesSignal()) {
      for (const prev of n.previousIds) {
        list.push({ fromId: prev, toId: n.clientId, key: `${prev}__${n.clientId}` });
      }
    }
    return list;
  });

  readonly nodeWidth = NODE_WIDTH;
  readonly nodeHeight = NODE_HEIGHT;

  // ---------- Geometria pomocnicza ----------

  private nodeById(id: string): OperationGraphNode | undefined {
    return this.nodesSignal().find(n => n.clientId === id);
  }

  // Anchory góra/dół — wyjście na środku dolnej krawędzi, wejście na środku górnej.
  outputAnchor(n: OperationGraphNode): Point {
    return { x: n.x + NODE_WIDTH / 2, y: n.y + NODE_HEIGHT };
  }

  inputAnchor(n: OperationGraphNode): Point {
    return { x: n.x + NODE_WIDTH / 2, y: n.y };
  }

  edgePath(edge: { fromId: string; toId: string }): string {
    const from = this.nodeById(edge.fromId);
    const to = this.nodeById(edge.toId);
    if (!from || !to) return '';
    return this.bezier(this.outputAnchor(from), this.inputAnchor(to));
  }

  pendingPath(): string {
    const fromId = this.connectingFrom();
    const cursor = this.pointerXY();
    if (!fromId || !cursor) return '';
    const from = this.nodeById(fromId);
    if (!from) return '';
    return this.bezier(this.outputAnchor(from), cursor);
  }

  edgeMidpoint(edge: { fromId: string; toId: string }): Point | null {
    const from = this.nodeById(edge.fromId);
    const to = this.nodeById(edge.toId);
    if (!from || !to) return null;
    const a = this.outputAnchor(from);
    const b = this.inputAnchor(to);
    return { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 };
  }

  // Krzywa Béziera „w pionie" — punkty kontrolne wysunięte na pół odległości w Y,
  // dzięki czemu linia płynnie schodzi z dolnego anchora do górnego, niezależnie
  // od tego, czy operacja-cel jest pod, obok czy nawet nad źródłową.
  private bezier(a: Point, b: Point): string {
    const dy = Math.max(40, Math.abs(b.y - a.y) / 2);
    return `M ${a.x},${a.y} C ${a.x},${a.y + dy} ${b.x},${b.y - dy} ${b.x},${b.y}`;
  }

  // ---------- Drag węzłów ----------

  onNodePointerDown(event: PointerEvent, node: OperationGraphNode): void {
    if (event.button !== 0) return;
    // Klik w handle (in/out) ma swoje handlery — nie chcemy go traktować jako drag węzła.
    const target = event.target as HTMLElement;
    if (target.closest('[data-handle]')) return;

    event.preventDefault();
    (event.target as Element).setPointerCapture?.(event.pointerId);

    const containerPoint = this.toContainerPoint(event);
    this.dragging = {
      clientId: node.clientId,
      offsetX: containerPoint.x - node.x,
      offsetY: containerPoint.y - node.y
    };
  }

  // ---------- Rysowanie krawędzi ----------

  onOutputHandlePointerDown(event: PointerEvent, node: OperationGraphNode): void {
    if (event.button !== 0) return;
    event.stopPropagation();
    event.preventDefault();
    // Nie wołamy setPointerCapture — w przeciwnym razie pointerup w docelowym węźle
    // trafiłby do uchwytu źródłowego (capture) i nigdy nie odpaliłby nasłuchu na węźle
    // docelowym, więc nie wykrylibyśmy "drop on target".
    this.connectingFrom.set(node.clientId);
    this.pointerXY.set(this.toContainerPoint(event));
  }

  onNodePointerUp(event: PointerEvent, node: OperationGraphNode): void {
    const fromId = this.connectingFrom();
    if (!fromId) return;
    event.stopPropagation();
    this.tryConnect(fromId, node.clientId);
    this.resetInteraction();
  }

  onNodePointerEnter(node: OperationGraphNode): void {
    if (this.connectingFrom() && this.connectingFrom() !== node.clientId) {
      this.hoveredTarget.set(node.clientId);
    }
  }

  onNodePointerLeave(node: OperationGraphNode): void {
    if (this.hoveredTarget() === node.clientId) {
      this.hoveredTarget.set(null);
    }
  }

  // ---------- Krawędzie: usuwanie ----------

  onEdgePointerEnter(key: string): void {
    if (!this.connectingFrom()) {
      this.hoveredEdgeKey.set(key);
    }
  }

  onEdgePointerLeave(): void {
    this.hoveredEdgeKey.set(null);
  }

  onRemoveEdge(event: Event, edge: EdgeEvent): void {
    event.stopPropagation();
    this.edgeRemoved.emit(edge);
  }

  // ---------- Globalne ruchy / koniec gestu ----------

  @HostListener('pointermove', ['$event'])
  onPointerMove(event: PointerEvent): void {
    if (this.dragging) {
      const p = this.toContainerPoint(event);
      const newX = Math.max(0, p.x - this.dragging.offsetX);
      const newY = Math.max(0, p.y - this.dragging.offsetY);
      this.nodeMoved.emit({ clientId: this.dragging.clientId, x: newX, y: newY });
    } else if (this.connectingFrom()) {
      this.pointerXY.set(this.toContainerPoint(event));
    }
  }

  @HostListener('pointerup', ['$event'])
  onPointerUp(_event: PointerEvent): void {
    this.dragging = null;
    if (this.connectingFrom()) {
      this.resetInteraction();
    }
  }

  // Fallback: jeśli user puścił przycisk poza obszarem komponentu, host-level
  // listener nie odpali, ale document-level łapie to zawsze.
  @HostListener('document:pointerup')
  onDocumentPointerUp(): void {
    this.dragging = null;
    if (this.connectingFrom()) {
      this.resetInteraction();
    }
  }

  @HostListener('pointercancel')
  onPointerCancel(): void {
    this.dragging = null;
    this.resetInteraction();
  }

  private resetInteraction(): void {
    this.connectingFrom.set(null);
    this.pointerXY.set(null);
    this.hoveredTarget.set(null);
  }

  private tryConnect(fromId: string, toId: string): void {
    if (fromId === toId) return;
    this.edgeAdded.emit({ fromId, toId });
  }

  private toContainerPoint(event: PointerEvent): Point {
    const rect = this.host.nativeElement.getBoundingClientRect();
    return { x: event.clientX - rect.left, y: event.clientY - rect.top };
  }

  // Wewnętrzny rozmiar płótna SVG — pilnuje, żeby wszystko mieściło się
  // nawet jeśli user przeciągnie węzeł daleko w prawo/dół.
  readonly canvasSize = computed(() => {
    const nodes = this.nodesSignal();
    let maxX = 800;
    let maxY = 400;
    for (const n of nodes) {
      maxX = Math.max(maxX, n.x + NODE_WIDTH + 40);
      maxY = Math.max(maxY, n.y + NODE_HEIGHT + 40);
    }
    return { width: maxX, height: maxY };
  });

  readonly handleRadius = HANDLE_RADIUS;
}
