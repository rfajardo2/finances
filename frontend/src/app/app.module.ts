import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { BrowserAnimationsModule } from '@angular/platform-browser/animations';
import { HttpClientModule, HTTP_INTERCEPTORS } from '@angular/common/http';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

import { AppComponent } from './app.component';
import { AppRoutingModule } from './app-routing.module';
import { AuthInterceptor } from './core/interceptors/auth.interceptor';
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

@NgModule({
  declarations: [
    AppComponent,
    MainLayoutComponent,
    LoginPageComponent,
    RegisterPageComponent,
    DashboardPageComponent,
    AccountPageComponent,
    CategoriesPageComponent,
    IncomesPageComponent,
    ExpensesPageComponent,
    ReportsPageComponent,
    CalendarPageComponent,
    ChecklistPageComponent,
    SettingsPageComponent
  ],
  imports: [
    BrowserModule,
    BrowserAnimationsModule,
    HttpClientModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
    AppRoutingModule,
    MatIconModule,
    MatProgressSpinnerModule
  ],
  providers: [{ provide: HTTP_INTERCEPTORS, useClass: AuthInterceptor, multi: true }],
  bootstrap: [AppComponent]
})
export class AppModule {}
