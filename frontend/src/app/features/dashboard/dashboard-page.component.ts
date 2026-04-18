import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../core/services/api.service';
import { DashboardPeriodCard, DashboardSummary } from '../../core/models/api.models';

@Component({
  selector: 'app-dashboard-page',
  standalone: false,
  templateUrl: './dashboard-page.component.html',
  styleUrls: ['./feature-pages.scss']
})
export class DashboardPageComponent implements OnInit {
  summary: DashboardSummary = this.createEmptySummary();
  isLoading = true;
  errorMessage = '';
  startDate = '';
  endDate = '';
  activePeriodIndex = 1;

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.setCurrentMonthRange();
    this.loadDashboard();
  }

  get trendMaxValue(): number {
    if (!this.summary.monthlyTrend.length) {
      return 1;
    }

    const maxValue = Math.max(...this.summary.monthlyTrend.flatMap((point) => [point.income, point.expense]));
    return maxValue > 0 ? maxValue : 1;
  }

  get expenseRatio(): number {
    if (this.summary.totalIncome <= 0) {
      return this.summary.totalExpense > 0 ? 100 : 0;
    }

    return Math.min(100, Math.round((this.summary.totalExpense / this.summary.totalIncome) * 100));
  }

  get incomeVsExpenseMax(): number {
    return Math.max(this.summary.totalIncome, this.summary.totalExpense, 1);
  }

  get incomeShareWidth(): number {
    return Math.max(4, Math.round((this.summary.totalIncome / this.incomeVsExpenseMax) * 100));
  }

  get expenseShareWidth(): number {
    return Math.max(this.summary.totalExpense > 0 ? 4 : 0, Math.round((this.summary.totalExpense / this.incomeVsExpenseMax) * 100));
  }

  get savingsRatio(): number {
    if (this.summary.totalIncome <= 0) {
      return 0;
    }

    return Math.max(0, Math.round((this.summary.savings / this.summary.totalIncome) * 100));
  }

  get balanceHealthLabel(): string {
    if (this.summary.netBalance > 0) return 'Saludable';
    if (this.summary.netBalance === 0) return 'En equilibrio';
    return 'Riesgo';
  }

  get balanceHealthClass(): string {
    if (this.summary.netBalance > 0) return 'success';
    if (this.summary.netBalance === 0) return 'info';
    return 'danger';
  }

  get upcomingIncomeCount(): number {
    return this.summary.upcomingMovements.filter((item) => item.movementType === 'Income').length;
  }

  get upcomingExpenseCount(): number {
    return this.summary.upcomingMovements.filter((item) => item.movementType === 'Expense').length;
  }

  get upcomingTotal(): number {
    return this.summary.upcomingMovements.reduce((sum, item) => sum + (item.amount ?? 0), 0);
  }

  get movementDetails() {
    return this.summary.movementDetails ?? [];
  }

  get periodCards(): DashboardPeriodCard[] {
    return this.summary.periodCards?.length ? this.summary.periodCards : this.createDefaultPeriodCards();
  }

  get activePeriodCard(): DashboardPeriodCard {
    return this.periodCards[this.activePeriodIndex] ?? this.periodCards[1] ?? this.periodCards[0];
  }

  get activePeriodKind(): string {
    return this.getCardKind(this.activePeriodCard);
  }

  get activePeriodSavingsRatio(): number {
    const card = this.activePeriodCard;
    if (!card || card.income <= 0) {
      return 0;
    }

    return Math.max(0, Math.round((card.balance / card.income) * 100));
  }

  get activePeriodHealthLabel(): string {
    const card = this.activePeriodCard;
    if (card.isProjected || this.activePeriodKind === 'projected') return card.balance >= 0 ? 'Estimado positivo' : 'Estimado en riesgo';
    if (card.balance > 0) return 'Saludable';
    if (card.balance === 0) return 'En equilibrio';
    return 'Riesgo';
  }

  get activePeriodHealthClass(): string {
    const balance = this.activePeriodCard?.balance ?? 0;
    if (balance > 0) return 'success';
    if (balance === 0) return 'info';
    return 'danger';
  }

  getBarHeight(value: number): number {
    const normalized = (value / this.trendMaxValue) * 100;
    return Math.max(6, Math.min(100, normalized));
  }

  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('es-CO', {
      style: 'currency',
      currency: 'COP',
      maximumFractionDigits: 0
    }).format(amount || 0);
  }

  getMovementTypeLabel(type: string): string {
    return type === 'Income' ? 'Ingreso' : 'Egreso';
  }

  getMovementStatusLabel(status: string): string {
    const labels: Record<string, string> = {
      Pending: 'Pendiente',
      Completed: 'Realizado',
      Partial: 'Parcial',
      Cancelled: 'Cancelado',
      Overdue: 'Vencido',
      Budgeted: 'Presupuestado',
      Confirmed: 'Confirmado'
    };

    return labels[status] ?? status;
  }

  getMovementSignedAmount(item: { movementType: string; amount: number }): number {
    return item.movementType === 'Expense' ? -(item.amount ?? 0) : (item.amount ?? 0);
  }

  previousPeriodCard(): void {
    this.activePeriodIndex = this.activePeriodIndex === 0 ? this.periodCards.length - 1 : this.activePeriodIndex - 1;
  }

  nextPeriodCard(): void {
    this.activePeriodIndex = this.activePeriodIndex === this.periodCards.length - 1 ? 0 : this.activePeriodIndex + 1;
  }

  selectPeriodCard(index: number): void {
    this.activePeriodIndex = index;
  }

  getPeriodRange(card: DashboardPeriodCard): string {
    return `${card.from} al ${card.to}`;
  }

  loadDashboard(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.api.getDashboard({ from: this.startDate, to: this.endDate }).subscribe({
      next: (response: any) => {
        this.summary = response.data ?? this.createEmptySummary();
        this.setActivePeriodToCurrent();
        this.isLoading = false;
      },
      error: (error) => {
        this.summary = this.createEmptySummary();
        this.errorMessage = error?.error?.message || 'No fue posible cargar el dashboard en este momento.';
        this.isLoading = false;
      }
    });
  }

  onDateRangeChange(): void {
    if (!this.startDate || !this.endDate) {
      return;
    }

    if (this.startDate > this.endDate) {
      this.errorMessage = 'La fecha inicio no puede ser mayor que la fecha fin.';
      return;
    }

    this.loadDashboard();
  }

  resetToCurrentMonth(): void {
    this.setCurrentMonthRange();
    this.loadDashboard();
  }

  private setCurrentMonthRange(): void {
    const today = new Date();
    const firstDay = new Date(today.getFullYear(), today.getMonth(), 1);
    const lastDay = new Date(today.getFullYear(), today.getMonth() + 1, 0);
    this.startDate = this.toInputDate(firstDay);
    this.endDate = this.toInputDate(lastDay);
  }

  private toInputDate(date: Date): string {
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }

  private createEmptySummary(): DashboardSummary {
    return {
      totalIncome: 0,
      totalExpense: 0,
      netBalance: 0,
      pendingIncome: 0,
      pendingExpense: 0,
      savings: 0,
      periodCards: this.createDefaultPeriodCards(),
      kpis: [
        { title: 'Ingresos', value: '$0', variant: 'success' },
        { title: 'Egresos', value: '$0', variant: 'danger' },
        { title: 'Balance', value: '$0', variant: 'info' }
      ],
      monthlyTrend: [],
      upcomingMovements: [],
      movementDetails: []
    };
  }

  private setActivePeriodToCurrent(): void {
    const currentIndex = this.periodCards.findIndex((card) => this.getCardKind(card) === 'current');
    this.activePeriodIndex = currentIndex >= 0 ? currentIndex : 0;
  }

  private getCardKind(card: DashboardPeriodCard | any): string {
    return `${card?.kind ?? card?.Kind ?? ''}`.toLowerCase();
  }

  private createDefaultPeriodCards(): DashboardPeriodCard[] {
    return [
      {
        kind: 'previous',
        title: 'Periodo anterior',
        subtitle: 'Mismo rango calculado hacia atras.',
        from: this.startDate,
        to: this.endDate,
        income: 0,
        expense: 0,
        balance: 0,
        pendingIncome: 0,
        pendingExpense: 0,
        isProjected: false
      },
      {
        kind: 'current',
        title: 'Periodo actual',
        subtitle: 'Rango seleccionado confirmado por checklist.',
        from: this.startDate,
        to: this.endDate,
        income: this.summary?.totalIncome ?? 0,
        expense: this.summary?.totalExpense ?? 0,
        balance: this.summary?.netBalance ?? 0,
        pendingIncome: this.summary?.pendingIncome ?? 0,
        pendingExpense: this.summary?.pendingExpense ?? 0,
        isProjected: false
      },
      {
        kind: 'projected',
        title: 'Periodo estimado',
        subtitle: 'Mismo rango proyectado hacia adelante.',
        from: this.startDate,
        to: this.endDate,
        income: 0,
        expense: 0,
        balance: 0,
        pendingIncome: 0,
        pendingExpense: 0,
        isProjected: true
      }
    ];
  }
}
