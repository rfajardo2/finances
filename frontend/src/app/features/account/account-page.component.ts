import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';

interface UserAccountDto {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  preferredCurrency: string;
  timeZone: string;
  status: string;
  primaryUserId?: string | null;
  roles: string[];
}

@Component({
  selector: 'app-account-page',
  standalone: false,
  templateUrl: './account-page.component.html',
  styleUrls: ['./account-page.component.scss']
})
export class AccountPageComponent implements OnInit {
  loading = true;
  error = '';
  user: UserAccountDto | null = null;

  constructor(
    private readonly api: ApiService,
    private readonly authService: AuthService
  ) {}

  ngOnInit(): void {
    this.loadAccount();
  }

  get fullName(): string {
    if (!this.user) return this.authService.getSession()?.fullName || 'Usuario';
    return `${this.user.firstName} ${this.user.lastName}`.trim();
  }

  get initials(): string {
    const name = this.fullName.trim();
    if (!name) return 'U';
    return name
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() || '')
      .join('');
  }

  loadAccount(): void {
    const session = this.authService.getSession();
    if (!session?.userId) {
      this.loading = false;
      this.error = 'No fue posible identificar la sesion actual.';
      return;
    }

    this.loading = true;
    this.error = '';

    this.api.getUserById(session.userId).subscribe({
      next: (response: any) => {
        this.user = response?.data ?? response;
        this.loading = false;
      },
      error: () => {
        this.error = 'No fue posible cargar los datos de tu cuenta.';
        this.loading = false;
      }
    });
  }
}
