import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { ApiResponse, DashboardSummary } from '../models/api.models';
import { ApiEndpointService } from './api-endpoint.service';

@Injectable({ providedIn: 'root' })
export class ApiService {
  constructor(private readonly http: HttpClient, private readonly endpoints: ApiEndpointService) {}

  getDashboard(period: { from?: string; to?: string; }) {
    let params = new HttpParams();
    if (period.from) params = params.set('from', period.from);
    if (period.to) params = params.set('to', period.to);
    return this.http.get<ApiResponse<DashboardSummary>>(this.endpoints.buildUrl('/dashboard/summary'), { params });
  }

  getIncomeCategories() { return this.http.get(this.endpoints.buildUrl('/categories/income')); }
  getExpenseCategories() { return this.http.get(this.endpoints.buildUrl('/categories/expense')); }
  createIncomeCategory(payload: unknown) { return this.http.post(this.endpoints.buildUrl('/categories/income'), payload); }
  createExpenseCategory(payload: unknown) { return this.http.post(this.endpoints.buildUrl('/categories/expense'), payload); }
  getIncomes() { return this.http.get(this.endpoints.buildUrl('/incomes')); }
  getIncomeOptions() { return this.http.get(this.endpoints.buildUrl('/incomes/options')); }
  createIncome(payload: unknown) { return this.http.post(this.endpoints.buildUrl('/incomes'), payload); }
  updateIncome(id: string, payload: unknown) { return this.http.put(this.endpoints.buildUrl(`/incomes/${id}`), payload); }
  deleteIncome(id: string) { return this.http.delete(this.endpoints.buildUrl(`/incomes/${id}`)); }
  getExpenses() { return this.http.get(this.endpoints.buildUrl('/expenses')); }
  getExpenseOptions() { return this.http.get(this.endpoints.buildUrl('/expenses/options')); }
  createExpense(payload: unknown) { return this.http.post(this.endpoints.buildUrl('/expenses'), payload); }
  updateExpense(id: string, payload: unknown) { return this.http.put(this.endpoints.buildUrl(`/expenses/${id}`), payload); }
  deleteExpense(id: string) { return this.http.delete(this.endpoints.buildUrl(`/expenses/${id}`)); }
  getFinancialReport(from: string, to: string) { return this.http.get(this.endpoints.buildUrl(`/reports/financial?from=${from}&to=${to}`)); }
  getCalendarEvents(from: string, to: string) { return this.http.get(this.endpoints.buildUrl(`/calendar/events?from=${from}&to=${to}`)); }

  getChecklist(from?: string, to?: string) {
    let params = new HttpParams();
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get(this.endpoints.buildUrl('/checklist/pending'), { params });
  }

  createQuickChecklistItem(payload: unknown) { return this.http.post(this.endpoints.buildUrl('/checklist/quick'), payload); }
  updateChecklistStatus(id: string, payload: unknown) { return this.http.put(this.endpoints.buildUrl(`/checklist/${id}/status`), payload); }
  getSettings() { return this.http.get(this.endpoints.buildUrl('/settings/user')); }
  getUsers() { return this.http.get(this.endpoints.buildUrl('/users')); }
  getUserById(id: string) { return this.http.get(this.endpoints.buildUrl(`/users/${id}`)); }
  createUser(payload: unknown) { return this.http.post(this.endpoints.buildUrl('/users'), payload); }
  updateUser(id: string, payload: unknown) { return this.http.put(this.endpoints.buildUrl(`/users/${id}`), payload); }
  deleteUser(id: string) { return this.http.delete(this.endpoints.buildUrl(`/users/${id}`)); }
}
