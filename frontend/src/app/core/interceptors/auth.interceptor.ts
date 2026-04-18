import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler } from '@angular/common/http';
import { AuthService } from '../services/auth.service';

@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  constructor(private readonly authService: AuthService) {}

  intercept(req: HttpRequest<unknown>, next: HttpHandler) {
    const token = this.authService.getToken();
    const headers: Record<string, string> = {
      'ngrok-skip-browser-warning': 'true'
    };

    if (!token) {
      return next.handle(req.clone({ setHeaders: headers }));
    }

    return next.handle(req.clone({
      setHeaders: {
        ...headers,
        Authorization: `Bearer ${token}`
      }
    }));
  }
}
