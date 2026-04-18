import { Component } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-login-page',
  standalone: false,
  templateUrl: './login-page.component.html',
  styleUrls: ['./auth-pages.component.scss']
})
export class LoginPageComponent {
  showPassword = false;
  notification: { type: 'error' | 'success'; message: string; } | null = null;
  private notificationTimeoutId: ReturnType<typeof setTimeout> | null = null;
  readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required]
  });

  constructor(
    private readonly fb: FormBuilder,
    private readonly authService: AuthService,
    private readonly router: Router
  ) {}

  togglePasswordVisibility(): void {
    this.showPassword = !this.showPassword;
  }

  dismissNotification(): void {
    this.notification = null;
    if (this.notificationTimeoutId) {
      clearTimeout(this.notificationTimeoutId);
      this.notificationTimeoutId = null;
    }
  }

  private showNotification(type: 'error' | 'success', message: string): void {
    this.dismissNotification();
    this.notification = { type, message };
    this.notificationTimeoutId = setTimeout(() => {
      this.notification = null;
      this.notificationTimeoutId = null;
    }, 5000);
  }

  submit(): void {
    if (this.form.invalid) {
      this.showNotification('error', 'Completa correo y contrasena antes de continuar.');
      return;
    }

    this.dismissNotification();
    this.authService.login(this.form.getRawValue() as { email: string; password: string; }).subscribe({
      next: () => this.router.navigate(['/dashboard']),
      error: (err) => {
        this.showNotification(
          'error',
          err.error?.message ?? 'No fue posible iniciar sesion. Verifica tus credenciales o la conexion con la API.'
        );
      }
    });
  }
}
