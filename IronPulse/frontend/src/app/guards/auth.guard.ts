import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const guestGuard: CanActivateFn = async () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  await auth.init();
  const user = auth.user();
  if (user) {
    return router.createUrlTree([auth.defaultRouteForUser(user)]);
  }
  return true;
};

export function roleGuard(portal: 'staff' | 'member'): CanActivateFn {
  return async () => {
    const auth = inject(AuthService);
    const router = inject(Router);

    await auth.init();
    const user = auth.user();
    if (!user) {
      return router.createUrlTree(['/login']);
    }

    const isMember = user.role === 'member';
    if ((portal === 'member' && isMember) || (portal === 'staff' && !isMember)) {
      return true;
    }

    return router.createUrlTree([auth.defaultRouteForUser(user)]);
  };
}
