import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../core/services/api.service';

interface CalendarDayCell {
  date: Date;
  isoDate: string;
  isCurrentMonth: boolean;
  isToday: boolean;
  isFuture: boolean;
  incomeCount: number;
  expenseCount: number;
  incomeTotal: number;
  expenseTotal: number;
  events: any[];
}

@Component({
  selector: 'app-calendar-page',
  standalone: false,
  templateUrl: './calendar-page.component.html',
  styleUrls: ['./feature-pages.scss']
})
export class CalendarPageComponent implements OnInit {
  events: any[] = [];
  calendarDays: CalendarDayCell[] = [];
  currentMonth = new Date(new Date().getFullYear(), new Date().getMonth(), 1);
  selectedDayIso = '';
  isLoading = false;

  readonly weekDays = ['Lun', 'Mar', 'Mie', 'Jue', 'Vie', 'Sab', 'Dom'];

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.loadMonth();
  }

  get monthTitle(): string {
    return new Intl.DateTimeFormat('es-CO', { month: 'long', year: 'numeric' }).format(this.currentMonth);
  }

  get selectedDay(): CalendarDayCell | undefined {
    return this.calendarDays.find(day => day.isoDate === this.selectedDayIso);
  }

  previousMonth(): void {
    this.currentMonth = new Date(this.currentMonth.getFullYear(), this.currentMonth.getMonth() - 1, 1);
    this.loadMonth();
  }

  nextMonth(): void {
    this.currentMonth = new Date(this.currentMonth.getFullYear(), this.currentMonth.getMonth() + 1, 1);
    this.loadMonth();
  }

  goToCurrentMonth(): void {
    const today = new Date();
    this.currentMonth = new Date(today.getFullYear(), today.getMonth(), 1);
    this.loadMonth();
  }

  selectDay(day: CalendarDayCell): void {
    this.selectedDayIso = day.isoDate;
  }

  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('es-CO', {
      style: 'currency',
      currency: 'COP',
      maximumFractionDigits: 0
    }).format(amount || 0);
  }

  trackByIso(_: number, day: CalendarDayCell): string {
    return day.isoDate;
  }

  private loadMonth(): void {
    const range = this.getMonthRange(this.currentMonth);
    this.isLoading = true;
    this.api.getCalendarEvents(range.from, range.to).subscribe({
      next: (response: any) => {
        this.events = response.data ?? [];
        this.calendarDays = this.buildCalendarGrid(this.currentMonth, this.events);
        this.selectedDayIso = this.getDefaultSelectedDay(this.calendarDays);
        this.isLoading = false;
      },
      error: () => {
        this.events = [];
        this.calendarDays = this.buildCalendarGrid(this.currentMonth, []);
        this.selectedDayIso = this.getDefaultSelectedDay(this.calendarDays);
        this.isLoading = false;
      }
    });
  }

  private getMonthRange(baseDate: Date): { from: string; to: string } {
    const firstDay = new Date(baseDate.getFullYear(), baseDate.getMonth(), 1);
    const lastDay = new Date(baseDate.getFullYear(), baseDate.getMonth() + 1, 0);
    return { from: this.toInputDate(firstDay), to: this.toInputDate(lastDay) };
  }

  private buildCalendarGrid(baseDate: Date, events: any[]): CalendarDayCell[] {
    const firstDayOfMonth = new Date(baseDate.getFullYear(), baseDate.getMonth(), 1);
    const startOffset = (firstDayOfMonth.getDay() + 6) % 7;
    const gridStart = new Date(firstDayOfMonth);
    gridStart.setDate(firstDayOfMonth.getDate() - startOffset);

    const todayIso = this.toInputDate(new Date());
    const grouped = this.groupEventsByDay(events);
    const days: CalendarDayCell[] = [];

    for (let index = 0; index < 42; index += 1) {
      const date = new Date(gridStart);
      date.setDate(gridStart.getDate() + index);
      const isoDate = this.toInputDate(date);
      const dayEvents = grouped.get(isoDate) ?? [];
      const incomeEvents = dayEvents.filter(event => event.movementType === 'Income');
      const expenseEvents = dayEvents.filter(event => event.movementType === 'Expense');

      days.push({
        date,
        isoDate,
        isCurrentMonth: date.getMonth() === baseDate.getMonth(),
        isToday: isoDate === todayIso,
        isFuture: isoDate > todayIso,
        incomeCount: incomeEvents.length,
        expenseCount: expenseEvents.length,
        incomeTotal: incomeEvents.reduce((sum, event) => sum + (event.amount ?? 0), 0),
        expenseTotal: expenseEvents.reduce((sum, event) => sum + (event.amount ?? 0), 0),
        events: dayEvents
      });
    }

    return days;
  }

  private groupEventsByDay(events: any[]): Map<string, any[]> {
    const grouped = new Map<string, any[]>();
    for (const event of events) {
      const bucket = grouped.get(event.date) ?? [];
      bucket.push(event);
      grouped.set(event.date, bucket);
    }
    return grouped;
  }

  private getDefaultSelectedDay(days: CalendarDayCell[]): string {
    const currentMonthDayWithEvents = days.find(day => day.isCurrentMonth && day.events.length > 0);
    if (currentMonthDayWithEvents) {
      return currentMonthDayWithEvents.isoDate;
    }

    const today = this.toInputDate(new Date());
    const currentMonthToday = days.find(day => day.isoDate === today && day.isCurrentMonth);
    if (currentMonthToday) {
      return currentMonthToday.isoDate;
    }

    return days.find(day => day.isCurrentMonth)?.isoDate ?? days[0]?.isoDate ?? '';
  }

  private toInputDate(date: Date): string {
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }
}
