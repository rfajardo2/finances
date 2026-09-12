import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { tap } from 'rxjs';
import { ApiResponse, AuthResponse } from '../models/api.models';
import { ApiEndpointService } from './api-endpoint.service';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly tokenKey = 'finances_token';
  private readonly sessionKey = 'finances_session';

  constructor(private readonly http: HttpClient, private readonly endpoints: ApiEndpointService) {}

  login(payload: { email: string; password: string; }) {
    return this.http.post<ApiResponse<AuthResponse>>(this.endpoints.buildUrl('/auth/login'), payload).pipe(
      tap((response) => {
        localStorage.setItem(this.tokenKey, response.data.accessToken);
        localStorage.setItem(this.sessionKey, JSON.stringify(response.data));
      })
    );
  }

  register(payload: Record<string, unknown>) {
    return this.http.post<ApiResponse<AuthResponse>>(this.endpoints.buildUrl('/auth/register'), payload);
  }

  getToken(): string | null {
    return localStorage.getItem(this.tokenKey);
  }

  getSession(): AuthResponse | null {
    const raw = localStorage.getItem(this.sessionKey);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as AuthResponse;
    } catch {
      this.logout();
      return null;
    }
  }

  isAuthenticated(): boolean {
    return !!this.getToken();
  }

  hasRole(role: string): boolean {
    return this.getSession()?.roles?.some((userRole) => userRole.toLowerCase() === role.toLowerCase()) ?? false;
  }

  logout(): void {
    localStorage.removeItem(this.tokenKey);
    localStorage.removeItem(this.sessionKey);
  }
}
