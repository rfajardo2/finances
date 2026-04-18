import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/services/auth.service';

@Component({
  selector: 'app-main-layout',
  standalone: false,
  templateUrl: './main-layout.component.html',
  styleUrls: ['./main-layout.component.scss']
})
export class MainLayoutComponent implements OnInit {
  readonly primaryMenu = [
    { label: 'Dashboard', route: '/dashboard', icon: '▦' },
    { label: 'Reportes', route: '/reports', icon: '▤' },
    { label: 'Calendario', route: '/calendar', icon: '◷' },
    { label: 'Checklist', route: '/checklist', icon: '✓' }
  ];

  readonly incomesMenu = [
    { label: 'Eventuales', route: '/incomes/eventual', icon: '+' },
    { label: 'Recurrentes', route: '/incomes/recurring', icon: '↻' }
  ];

  readonly expensesMenu = [
    { label: 'Eventuales', route: '/expenses/eventual', icon: '-' },
    { label: 'Recurrentes', route: '/expenses/recurring', icon: '↻' }
  ];

  readonly settingsMenu = [
    { label: 'Configuraciones', route: '/settings', icon: '⚙' },
    { label: 'Categorias', route: '/categories', icon: '◇' }
  ];

  incomesExpanded = true;
  expensesExpanded = true;
  settingsExpanded = true;
  sidebarCollapsed = false;
  currentTheme: 'dark' | 'light' = 'light';

  constructor(public readonly authService: AuthService, private readonly router: Router) {}

  ngOnInit(): void {
    const savedTheme = localStorage.getItem('finances_theme');
    this.currentTheme = savedTheme === 'dark' ? 'dark' : 'light';
    this.applyTheme();
  }

  get isIncomesSectionActive(): boolean {
    return this.incomesMenu.some((item) => this.router.url.startsWith(item.route));
  }

  get isExpensesSectionActive(): boolean {
    return this.expensesMenu.some((item) => this.router.url.startsWith(item.route));
  }

  get isSettingsSectionActive(): boolean {
    return this.settingsMenu.some((item) => this.router.url.startsWith(item.route));
  }

  get isLightMode(): boolean {
    return this.currentTheme === 'light';
  }

  get isAdministrator(): boolean {
    return this.authService.hasRole('Administrator');
  }

  toggleTheme(): void {
    this.currentTheme = this.currentTheme === 'dark' ? 'light' : 'dark';
    localStorage.setItem('finances_theme', this.currentTheme);
    this.applyTheme();
  }

  toggleSidebar(): void {
    this.sidebarCollapsed = !this.sidebarCollapsed;
  }

  toggleIncomesMenu(): void {
    if (this.sidebarCollapsed) {
      this.sidebarCollapsed = false;
      return;
    }
    this.incomesExpanded = !this.incomesExpanded;
  }

  toggleExpensesMenu(): void {
    if (this.sidebarCollapsed) {
      this.sidebarCollapsed = false;
      return;
    }
    this.expensesExpanded = !this.expensesExpanded;
  }

  toggleSettingsMenu(): void {
    if (this.sidebarCollapsed) {
      this.sidebarCollapsed = false;
      return;
    }
    this.settingsExpanded = !this.settingsExpanded;
  }

  goToAccount(): void {
    this.router.navigate(['/account']);
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }

  private applyTheme(): void {
    document.documentElement.setAttribute('data-theme', this.currentTheme);
  }
}
