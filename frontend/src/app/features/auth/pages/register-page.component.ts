import { Component } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-register-page',
  standalone: false,
  templateUrl: './register-page.component.html',
  styleUrls: ['./auth-pages.component.scss']
})
export class RegisterPageComponent {
  showPassword = false;
  loading = false;
  notification: { type: 'error' | 'success'; message: string; } | null = null;
  private notificationTimeoutId: ReturnType<typeof setTimeout> | null = null;
  readonly form = this.fb.group({
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phone: [''],
    password: ['', Validators.required],
    preferredCurrency: ['COP'],
    timeZone: ['America/Bogota'],
    role: ['PrimaryUser']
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
    if (this.form.invalid || this.loading) {
      this.form.markAllAsTouched();
      if (this.form.invalid) {
        this.showNotification('error', 'Completa los campos obligatorios para crear la cuenta.');
      }
      return;
    }

    this.dismissNotification();
    this.loading = true;
    this.authService.register(this.form.getRawValue()).subscribe({
      next: () => {
        this.showNotification('success', 'Cuenta creada correctamente. Ahora puedes iniciar sesion.');
        setTimeout(() => this.router.navigate(['/login']), 900);
      },
      error: (err) => {
        this.loading = false;
        this.showNotification(
          'error',
          err.error?.message ?? 'No fue posible registrar la cuenta en este momento.'
        );
      }
    });
  }
}
