import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard } from './core/guards/auth.guard';
import { MainLayoutComponent } from './layout/main-layout.component';
import { LoginPageComponent } from './features/auth/pages/login-page.component';
import { RegisterPageComponent } from './features/auth/pages/register-page.component';
import { DashboardPageComponent } from './features/dashboard/dashboard-page.component';
import { CategoriesPageComponent } from './features/categories/categories-page.component';
import { IncomesPageComponent } from './features/incomes/incomes-page.component';
import { ExpensesPageComponent } from './features/expenses/expenses-page.component';
import { ReportsPageComponent } from './features/reports/reports-page.component';
import { CalendarPageComponent } from './features/calendar/calendar-page.component';
import { ChecklistPageComponent } from './features/checklist/checklist-page.component';
import { SettingsPageComponent } from './features/settings/settings-page.component';
import { AccountPageComponent } from './features/account/account-page.component';

const routes: Routes = [
  { path: 'login', component: LoginPageComponent },
  { path: 'register', component: RegisterPageComponent },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [AuthGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', component: DashboardPageComponent },
      { path: 'account', component: AccountPageComponent },
      { path: 'categories', component: CategoriesPageComponent, canActivate: [AuthGuard], data: { roles: ['Administrator'] } },
      { path: 'incomes', pathMatch: 'full', redirectTo: 'incomes/eventual' },
      { path: 'incomes/eventual', component: IncomesPageComponent, data: { mode: 'eventual' } },
      { path: 'incomes/recurring', component: IncomesPageComponent, data: { mode: 'recurring' } },
      { path: 'expenses', pathMatch: 'full', redirectTo: 'expenses/eventual' },
      { path: 'expenses/eventual', component: ExpensesPageComponent, data: { mode: 'eventual' } },
      { path: 'expenses/recurring', component: ExpensesPageComponent, data: { mode: 'recurring' } },
      { path: 'reports', component: ReportsPageComponent },
      { path: 'calendar', component: CalendarPageComponent },
      { path: 'checklist', component: ChecklistPageComponent },
      { path: 'settings', component: SettingsPageComponent, canActivate: [AuthGuard], data: { roles: ['Administrator'] } }
    ]
  }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule {}
