import { Injectable } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivate, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
  constructor(private readonly authService: AuthService, private readonly router: Router) {}

  canActivate(route: ActivatedRouteSnapshot): boolean {
    if (!this.authService.isAuthenticated()) {
      this.router.navigate(['/login']);
      return false;
    }

    const allowedRoles = route.data?.['roles'] as string[] | undefined;
    if (!allowedRoles?.length || allowedRoles.some((role) => this.authService.hasRole(role))) {
      return true;
    }

    this.router.navigate(['/dashboard']);
    return false;
  }
}
