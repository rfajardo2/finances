import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { FormBuilder, Validators } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';

@Component({
  selector: 'app-expenses-page',
  standalone: false,
  templateUrl: './expenses-page.component.html',
  styleUrls: ['./feature-pages.scss']
})
export class ExpensesPageComponent implements OnInit {
  items: any[] = [];
  categories: any[] = [];
  paymentMethods: any[] = [];
  financialAccounts: any[] = [];
  editingId: string | null = null;
  deletingItem: any | null = null;
  notification: { type: 'success' | 'error'; message: string; } | null = null;
  pageMode: 'eventual' | 'recurring' = 'eventual';

  readonly eventExpenseTypes = [
    { value: 'Casual', label: 'Egreso casual' },
    { value: 'Eventual', label: 'Egreso eventual' },
    { value: 'Emergency', label: 'Egreso de emergencia' }
  ];

  readonly statuses = [
    { value: 'Pending', label: 'Pendiente' },
    { value: 'Completed', label: 'Pagado' },
    { value: 'Partial', label: 'Parcial' },
    { value: 'Cancelled', label: 'Cancelado' },
    { value: 'Overdue', label: 'Vencido' }
  ];

  readonly priorities = [
    { value: 'Low', label: 'Baja' },
    { value: 'Medium', label: 'Media' },
    { value: 'High', label: 'Alta' },
    { value: 'Critical', label: 'Critica' }
  ];

  readonly frequencies = [
    { value: 'Monthly', label: 'Mensual' },
    { value: 'BiWeekly', label: 'Quincenal' },
    { value: 'Weekly', label: 'Semanal' },
    { value: 'Yearly', label: 'Anual' },
    { value: 'Custom', label: 'Personalizada' }
  ];

  readonly customUnits = ['Days', 'Weeks', 'Months'];
  readonly monthlyRuleOptions = [
    { value: 'ExactDay', label: 'Dia exacto del mes' },
    { value: 'LastDayOfMonth', label: 'Ultimo dia del mes' }
  ];

  readonly form = this.fb.group({
    type: ['Eventual', Validators.required],
    expenseCategoryId: ['', Validators.required],
    concept: ['', Validators.required],
    description: [''],
    amount: [0, [Validators.required, Validators.min(1)]],
    paidAmount: [0],
    scheduledDate: [new Date().toISOString().substring(0, 10), Validators.required],
    actualDate: [''],
    status: ['Pending', Validators.required],
    priority: ['Medium', Validators.required],
    paymentMethodId: [''],
    financialAccountId: [''],
    tags: [''],
    notes: [''],
    recurrence: this.fb.group({
      frequency: ['Monthly'],
      interval: [1],
      startDate: [new Date().toISOString().substring(0, 10)],
      endDate: [''],
      dayOfMonth: [new Date().getDate()],
      daysOfWeek: [''],
      executionRule: ['ExactDay'],
      customIntervalUnit: ['Days'],
      autoGeneratePendingOccurrences: [true],
      includeInCalendar: [true],
      includeInChecklist: [true],
      generateNotification: [true]
    })
  });

  constructor(
    private readonly api: ApiService,
    private readonly fb: FormBuilder,
    private readonly route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    this.route.data.subscribe((data) => {
      this.pageMode = data['mode'] === 'recurring' ? 'recurring' : 'eventual';
      this.configureMode();
      this.cancelEdit();
      this.load();
    });

    this.api.getExpenseCategories().subscribe((r: any) => this.categories = r.data);
    this.api.getExpenseOptions().subscribe((r: any) => {
      this.paymentMethods = r.data.paymentMethods;
      this.financialAccounts = r.data.financialAccounts;
    });
  }

  get pageTitle(): string {
    return this.pageMode === 'recurring' ? (this.editingId ? 'Editar egreso recurrente' : 'Egresos recurrentes') : (this.editingId ? 'Editar egreso eventual' : 'Egresos eventuales');
  }

  get pageDescription(): string {
    return this.pageMode === 'recurring'
      ? 'Define egresos fijos como arriendo, suscripciones o pagos periodicos que deben reaparecer segun su regla.'
      : 'Registra egresos que ocurren una sola vez o sin una recurrencia fija.';
  }

  get badgeLabel(): string {
    return this.pageMode === 'recurring' ? 'Egreso fijo programado' : 'Registro manual por evento';
  }

  get showRecurringSection(): boolean {
    return this.pageMode === 'recurring';
  }

  get showMonthlyDayInput(): boolean {
    return this.form.get('recurrence.frequency')?.value === 'Monthly' && this.form.get('recurrence.executionRule')?.value !== 'LastDayOfMonth';
  }

  load(): void {
    this.api.getExpenses().subscribe((r: any) => {
      const all = r.data ?? [];
      this.items = all.filter((item: any) => this.pageMode === 'recurring' ? item.isRecurrent : !item.isRecurrent);
    });
  }

  edit(item: any): void {
    this.editingId = item.id;
    this.form.patchValue({
      type: this.pageMode === 'recurring' ? 'Recurrent' : item.type,
      expenseCategoryId: item.expenseCategoryId,
      concept: item.concept,
      description: item.description,
      amount: item.amount,
      paidAmount: item.paidAmount,
      scheduledDate: item.scheduledDate,
      actualDate: item.actualDate ?? '',
      status: item.status,
      priority: item.priority,
      paymentMethodId: item.paymentMethodId ?? '',
      financialAccountId: item.financialAccountId ?? '',
      tags: item.tags,
      notes: item.notes,
      recurrence: item.recurrence ? {
        frequency: item.recurrence.frequency,
        interval: item.recurrence.interval,
        startDate: item.recurrence.startDate,
        endDate: item.recurrence.endDate ?? '',
        dayOfMonth: item.recurrence.dayOfMonth ?? new Date(item.scheduledDate).getDate(),
        daysOfWeek: item.recurrence.daysOfWeek ?? '',
        executionRule: item.recurrence.executionRule ?? 'ExactDay',
        customIntervalUnit: item.recurrence.customIntervalUnit ?? 'Days',
        autoGeneratePendingOccurrences: item.recurrence.autoGeneratePendingOccurrences,
        includeInCalendar: item.recurrence.includeInCalendar,
        includeInChecklist: item.recurrence.includeInChecklist,
        generateNotification: item.recurrence.generateNotification
      } : {
        frequency: 'Monthly',
        interval: 1,
        startDate: item.scheduledDate,
        endDate: '',
        dayOfMonth: new Date(item.scheduledDate).getDate(),
        daysOfWeek: '',
        executionRule: 'ExactDay',
        customIntervalUnit: 'Days',
        autoGeneratePendingOccurrences: true,
        includeInCalendar: true,
        includeInChecklist: true,
        generateNotification: true
      }
    });
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  requestDelete(item: any, event?: Event): void {
    event?.stopPropagation();
    this.deletingItem = item;
  }

  cancelDelete(): void {
    this.deletingItem = null;
  }

  confirmDelete(): void {
    if (!this.deletingItem?.id) {
      return;
    }

    const deletedId = this.deletingItem.id;
    this.api.deleteExpense(deletedId).subscribe({
      next: () => {
        this.deletingItem = null;
        if (this.editingId === deletedId) {
          this.cancelEdit();
        }
        this.notification = { type: 'success', message: 'Egreso eliminado correctamente.' };
        this.load();
      },
      error: (err: any) => {
        this.deletingItem = null;
        this.notification = { type: 'error', message: this.getErrorMessage(err, 'No fue posible eliminar el egreso.') };
      }
    });
  }

  cancelEdit(): void {
    this.editingId = null;
    this.notification = null;
    this.form.reset({
      type: this.pageMode === 'recurring' ? 'Recurrent' : 'Eventual',
      expenseCategoryId: '',
      concept: '',
      description: '',
      amount: 0,
      paidAmount: 0,
      scheduledDate: new Date().toISOString().substring(0, 10),
      actualDate: '',
      status: 'Pending',
      priority: 'Medium',
      paymentMethodId: '',
      financialAccountId: '',
      tags: '',
      notes: '',
      recurrence: {
        frequency: 'Monthly',
        interval: 1,
        startDate: new Date().toISOString().substring(0, 10),
        endDate: '',
        dayOfMonth: new Date().getDate(),
        daysOfWeek: '',
        executionRule: 'ExactDay',
        customIntervalUnit: 'Days',
        autoGeneratePendingOccurrences: true,
        includeInCalendar: true,
        includeInChecklist: true,
        generateNotification: true
      }
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.notification = { type: 'error', message: 'Completa los campos obligatorios del egreso.' };
      return;
    }

    const raw = this.form.getRawValue();
    const recurrence = this.showRecurringSection ? {
      ...raw.recurrence,
      endDate: raw.recurrence?.endDate ? raw.recurrence.endDate : null,
      dayOfMonth: raw.recurrence?.executionRule === 'LastDayOfMonth' ? null : Number(raw.recurrence?.dayOfMonth ?? 1),
      interval: Number(raw.recurrence?.interval ?? 1),
      daysOfWeek: raw.recurrence?.daysOfWeek?.trim() || null,
      executionRule: raw.recurrence?.executionRule?.trim() || 'ExactDay',
      customIntervalUnit: raw.recurrence?.customIntervalUnit || null,
      isEnabled: true
    } : null;

    const payload = {
      ...raw,
      type: this.showRecurringSection ? 'Recurrent' : raw.type,
      amount: Number(raw.amount),
      paidAmount: Number(raw.paidAmount || 0),
      actualDate: raw.actualDate ? raw.actualDate : null,
      paymentMethodId: raw.paymentMethodId || null,
      financialAccountId: raw.financialAccountId || null,
      description: raw.description?.trim() ?? '',
      notes: raw.notes?.trim() ?? '',
      tags: raw.tags?.trim() ?? '',
      isRecurrent: this.showRecurringSection,
      recurrence
    };

    const request = this.editingId
      ? this.api.updateExpense(this.editingId, { ...payload, isActive: true })
      : this.api.createExpense(payload);

    request.subscribe({
      next: () => {
        this.notification = { type: 'success', message: this.editingId ? 'Egreso actualizado correctamente.' : 'Egreso registrado correctamente.' };
        this.load();
        this.cancelEdit();
      },
      error: (err: any) => {
        this.notification = { type: 'error', message: this.getErrorMessage(err, 'No fue posible guardar el egreso.') };
      }
    });
  }

  getStatusLabel(status: string): string {
    return this.statuses.find((item) => item.value === status)?.label ?? status;
  }

  getTypeLabel(type: string): string {
    if (type === 'Recurrent') return 'Egreso recurrente';
    return this.eventExpenseTypes.find((item) => item.value === type)?.label ?? type;
  }

  getPriorityLabel(priority: string): string {
    return this.priorities.find((item) => item.value === priority)?.label ?? priority;
  }

  getFrequencyLabel(frequency?: string): string {
    return this.frequencies.find((item) => item.value === frequency)?.label ?? 'Sin recurrencia';
  }

  private configureMode(): void {
    this.form.get('type')?.setValue(this.pageMode === 'recurring' ? 'Recurrent' : 'Eventual', { emitEvent: false });
  }

  private getErrorMessage(err: any, fallback: string): string {
    const validationErrors = err?.error?.errors;
    if (validationErrors && typeof validationErrors === 'object') {
      const firstEntry = Object.values(validationErrors)[0] as string[] | undefined;
      if (firstEntry?.length) {
        return firstEntry[0];
      }
    }

    return err?.error?.message || fallback;
  }
}
