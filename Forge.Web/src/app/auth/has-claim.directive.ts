import { Directive, EmbeddedViewRef, Input, TemplateRef, ViewContainerRef, effect, inject } from '@angular/core';
import { AuthService } from './auth.service';

/**
 * Renderuje element tylko, gdy zalogowany użytkownik ma którykolwiek z podanych claimów.
 * Przyjmuje pojedynczy klucz (`*hasClaim="'Roles.Create'"`) lub tablicę
 * (`*hasClaim="['Roles.Create', 'Roles.Update']"`).
 */
@Directive({
  selector: '[hasClaim]',
  standalone: true
})
export class HasClaimDirective {
  private readonly template = inject(TemplateRef<unknown>);
  private readonly viewContainer = inject(ViewContainerRef);
  private readonly auth = inject(AuthService);

  private viewRef: EmbeddedViewRef<unknown> | null = null;
  private required: string[] = [];

  constructor() {
    effect(() => {
      const owned = this.auth.claims();
      const ok = this.required.some(k => owned.has(k));
      this.render(ok);
    });
  }

  @Input() set hasClaim(value: string | readonly string[] | null | undefined) {
    this.required = !value ? [] : Array.isArray(value) ? [...value] : [value as string];
    const owned = this.auth.claims();
    const ok = this.required.some(k => owned.has(k));
    this.render(ok);
  }

  private render(show: boolean): void {
    if (show && !this.viewRef) {
      this.viewRef = this.viewContainer.createEmbeddedView(this.template);
    } else if (!show && this.viewRef) {
      this.viewContainer.clear();
      this.viewRef = null;
    }
  }
}
