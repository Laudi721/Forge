import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

/**
 * Tworzy guard, który wpuszcza tylko gdy użytkownik ma którykolwiek z podanych claimów.
 * Brak uprawnień -> redirect na /home.
 *
 * Zakłada, że route jest już chroniony przez authGuard (sprawdzanie zalogowania).
 */
export function requireClaims(...required: string[]): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    if (auth.hasAnyClaim(required)) {
      return true;
    }
    return router.parseUrl('/home');
  };
}
