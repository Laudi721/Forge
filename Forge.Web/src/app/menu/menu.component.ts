import { Component, OnInit, computed, inject } from '@angular/core';
import { MatExpansionModule } from '@angular/material/expansion';
import { AuthService } from '../auth/auth.service';
import { MenuItemComponent } from './menu-item.component';
import { MenuItem, MenuService } from './menu.service';

@Component({
  selector: 'app-menu',
  standalone: true,
  imports: [MatExpansionModule, MenuItemComponent],
  templateUrl: './menu.component.html',
  styleUrl: './menu.component.scss'
})
export class MenuComponent implements OnInit {
  private readonly menuService = inject(MenuService);
  private readonly auth = inject(AuthService);

  // Filtruje pozycje menu wg uprawnień użytkownika. Grupa znika, jeśli wszystkie
  // jej widoczne dzieci zostały odfiltrowane — żeby nie zostawiać pustych nagłówków.
  readonly items = computed(() => {
    const claims = this.auth.claims();
    return this.filter(this.menuService.items(), claims);
  });

  ngOnInit(): void {
    this.menuService.load().subscribe();
  }

  private filter(items: readonly MenuItem[], claims: ReadonlySet<string>): MenuItem[] {
    const result: MenuItem[] = [];
    for (const item of items) {
      if (item.claims?.length && !item.claims.some(k => claims.has(k))) {
        continue;
      }
      const children = this.filter(item.children ?? [], claims);
      if (item.type === 'Group' && (item.children?.length ?? 0) > 0 && children.length === 0) {
        continue;
      }
      result.push({ ...item, children });
    }
    return result;
  }
}
