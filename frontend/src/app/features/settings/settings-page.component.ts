import { Component, OnInit } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { ApiService } from '../../core/services/api.service';
import { ApiEndpointService, ApiConnectionConfig } from '../../core/services/api-endpoint.service';

interface AdminUserDto {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  preferredCurrency: string;
  timeZone: string;
  status: string | number;
  primaryUserId?: string | null;
  roles: string[];
}

@Component({
  selector: 'app-settings-page',
  standalone: false,
  templateUrl: './settings-page.component.html',
  styleUrls: ['./feature-pages.scss']
})
export class SettingsPageComponent implements OnInit {
  showPassword = false;
  readonly userForm = this.fb.group({
    firstName: [''],
    lastName: [''],
    email: [''],
    phone: [''],
    password: ['Admin123*'],
    preferredCurrency: ['COP'],
    timeZone: ['America/Bogota'],
    status: ['Active'],
    role: ['PrimaryUser'],
    primaryUserId: ['']
  });

  readonly apiConnectionForm = this.fb.group({
    mode: ['local'],
    apiUrl: ['']
  });

  settings: any;
  users: AdminUserDto[] = [];
  selectedUser: AdminUserDto | null = null;
  message = '';
  error = '';
  apiConfigMessage = '';
  apiConfigError = '';
  testingApiConnection = false;

  constructor(
    private readonly api: ApiService,
    private readonly fb: FormBuilder,
    private readonly http: HttpClient,
    private readonly endpointService: ApiEndpointService
  ) {}

  ngOnInit(): void {
    const connection = this.endpointService.getConfig();
    this.apiConnectionForm.patchValue(connection);
    this.api.getSettings().subscribe((r: any) => this.settings = r.data);
    this.loadUsers();
  }

  get formTitle(): string {
    return this.selectedUser ? 'Editar usuario' : 'Crear usuario asociado';
  }

  loadUsers(): void {
    this.api.getUsers().subscribe((r: any) => this.users = r.data ?? []);
  }

  saveUser(): void {
    this.message = '';
    this.error = '';
    if (this.selectedUser) {
      const payload = this.userForm.getRawValue();
      this.api.updateUser(this.selectedUser.id, payload).subscribe({
        next: () => {
          this.message = 'Usuario actualizado correctamente.';
          this.clearSelection();
          this.loadUsers();
        },
        error: (err) => this.error = err.error?.message ?? 'No fue posible actualizar el usuario.'
      });
      return;
    }

    this.api.createUser(this.userForm.getRawValue()).subscribe({
      next: () => {
        this.message = 'Usuario asociado creado correctamente.';
        this.clearSelection();
        this.loadUsers();
      },
      error: (err) => this.error = err.error?.message ?? 'No fue posible crear el usuario.'
    });
  }

  editUser(user: AdminUserDto): void {
    this.selectedUser = user;
    this.message = '';
    this.error = '';
    this.userForm.patchValue({
      firstName: user.firstName,
      lastName: user.lastName,
      email: user.email,
      phone: user.phone,
      password: '',
      preferredCurrency: user.preferredCurrency || 'COP',
      timeZone: user.timeZone || 'America/Bogota',
      status: String(user.status || 'Active'),
      role: user.roles?.includes('Administrator') ? 'Administrator' : 'PrimaryUser',
      primaryUserId: user.primaryUserId || ''
    });
  }

  clearSelection(): void {
    this.selectedUser = null;
    this.showPassword = false;
    this.error = '';
    this.userForm.reset({
      firstName: '',
      lastName: '',
      email: '',
      phone: '',
      password: 'Admin123*',
      preferredCurrency: 'COP',
      timeZone: 'America/Bogota',
      status: 'Active',
      role: 'PrimaryUser',
      primaryUserId: ''
    });
  }

  roleText(user: AdminUserDto): string {
    if (user.roles?.includes('Administrator')) return 'Administrador';
    return 'Usuario';
  }

  togglePasswordVisibility(): void {
    this.showPassword = !this.showPassword;
  }

  saveApiConnection(): void {
    const config = this.getApiConnectionFormValue();
    this.endpointService.saveConfig(config);
    this.apiConfigError = '';
    this.apiConfigMessage = 'Conexion de API guardada. Las siguientes consultas usaran esta URL.';
  }

  resetApiConnection(): void {
    this.endpointService.reset();
    const config = this.endpointService.getConfig();
    this.apiConnectionForm.patchValue(config);
    this.apiConfigError = '';
    this.apiConfigMessage = 'Conexion restablecida a la configuracion local por defecto.';
  }

  testApiConnection(): void {
    const config = this.getApiConnectionFormValue();
    const apiUrl = this.endpointService.normalize(config.apiUrl);
    this.testingApiConnection = true;
    this.apiConfigMessage = '';
    this.apiConfigError = '';

    this.http.get(`${apiUrl}/health`).subscribe({
      next: () => {
        this.testingApiConnection = false;
        this.apiConfigMessage = `Conexion exitosa con ${apiUrl}.`;
      },
      error: () => {
        this.testingApiConnection = false;
        this.apiConfigError = `No se pudo conectar con ${apiUrl}. Verifica que la API este corriendo, que el tunel este activo y que la URL sea HTTPS si la usara la APK.`;
      }
    });
  }

  deleteUser(user: AdminUserDto): void {
    const name = `${user.firstName} ${user.lastName}`.trim() || user.email;
    const confirmed = window.confirm(`¿Eliminar el usuario ${name}? Esta accion ocultara su cuenta y no borrara sus movimientos historicos.`);
    if (!confirmed) return;

    this.message = '';
    this.error = '';
    this.api.deleteUser(user.id).subscribe({
      next: () => {
        this.message = 'Usuario eliminado correctamente.';
        if (this.selectedUser?.id === user.id) {
          this.clearSelection();
        }
        this.loadUsers();
      },
      error: (err) => this.error = err.error?.message ?? 'No fue posible eliminar el usuario.'
    });
  }

  private getApiConnectionFormValue(): ApiConnectionConfig {
    const raw = this.apiConnectionForm.getRawValue();
    return {
      mode: (raw.mode || 'local') as ApiConnectionConfig['mode'],
      apiUrl: this.endpointService.normalize(raw.apiUrl || '')
    };
  }
}
