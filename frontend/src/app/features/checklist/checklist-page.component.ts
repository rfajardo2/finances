import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../core/services/api.service';

@Component({
  selector: 'app-checklist-page',
  standalone: false,
  templateUrl: './checklist-page.component.html',
  styleUrls: ['./feature-pages.scss']
})
export class ChecklistPageComponent implements OnInit {
  items: any[] = [];
  dateFrom = '';
  dateTo = '';
  isLoading = false;
  confirmingItem: any | null = null;
  viewingItem: any | null = null;
  editableAmount = '';
  editableActualDate = '';
  isFinalOccurrence = false;
  showQuickModal = false;
  quickType: 'Income' | 'Expense' = 'Expense';
  quickConcept = '';
  quickAmount = '';
  quickDueDate = '';
  quickNotes = '';
  notification: { type: 'success' | 'error'; message: string; } | null = null;
  private notificationTimer: number | null = null;

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    const today = new Date();
    const startOfMonth = new Date(today.getFullYear(), today.getMonth(), 1);
    const endOfMonth = new Date(today.getFullYear(), today.getMonth() + 1, 0);
    this.dateFrom = this.toInputDate(startOfMonth);
    this.dateTo = this.toInputDate(endOfMonth);
    this.quickDueDate = this.toInputDate(today);
    this.load();
  }

  get pendingItems(): any[] {
    return this.items.filter(item => item.status !== 'Done');
  }

  get completedItems(): any[] {
    return this.items.filter(item => item.status === 'Done');
  }

  load(): void {
    this.isLoading = true;
    this.api.getChecklist(this.dateFrom, this.dateTo).subscribe({
      next: (r: any) => {
        this.items = r.data ?? [];
        this.isLoading = false;
      },
      error: (err: any) => {
        this.notification = { type: 'error', message: err?.error?.message || 'No fue posible consultar el checklist.' };
        this.items = [];
        this.isLoading = false;
      }
    });
  }

  onDateRangeChange(): void {
    this.load();
  }

  applyCurrentMonth(): void {
    const today = new Date();
    this.dateFrom = this.toInputDate(new Date(today.getFullYear(), today.getMonth(), 1));
    this.dateTo = this.toInputDate(new Date(today.getFullYear(), today.getMonth() + 1, 0));
    this.load();
  }

  requestMarkDone(item: any): void {
    this.confirmingItem = item;
    this.editableAmount = `${item?.amount ?? 0}`;
    this.editableActualDate = item?.actualDate || item?.dueDate || '';
    this.isFinalOccurrence = false;
  }

  cancelConfirmation(): void {
    this.confirmingItem = null;
    this.editableAmount = '';
    this.editableActualDate = '';
    this.isFinalOccurrence = false;
  }

  viewItem(item: any): void {
    this.viewingItem = item;
  }

  closeViewModal(): void {
    this.viewingItem = null;
  }

  openQuickModal(): void {
    this.showQuickModal = true;
    this.quickType = 'Expense';
    this.quickConcept = '';
    this.quickAmount = '';
    this.quickDueDate = this.quickDueDate || new Date().toISOString().substring(0, 10);
    this.quickNotes = '';
  }

  cancelQuickModal(): void {
    this.showQuickModal = false;
  }

  createQuickItem(): void {
    const amount = Number(this.quickAmount);
    if (!this.quickConcept.trim() || !Number.isFinite(amount) || amount <= 0 || !this.quickDueDate) {
      this.showNotification('error', 'Completa concepto, valor y fecha del pendiente imprevisto.');
      return;
    }

    const payload = {
      sourceType: this.quickType,
      concept: this.quickConcept.trim(),
      amount,
      dueDate: this.quickDueDate,
      notes: this.quickNotes.trim()
    };

    this.api.createQuickChecklistItem(payload).subscribe({
      next: () => {
        this.showQuickModal = false;
        this.showNotification('success', 'Imprevisto agregado al checklist correctamente.');
        this.load();
      },
      error: (err: any) => {
        this.showNotification('error', this.getErrorMessage(err, 'No fue posible agregar el imprevisto.'));
      }
    });
  }

  confirmMarkDone(): void {
    if (!this.confirmingItem) {
      return;
    }

    const item = this.confirmingItem;
    const parsedAmount = Number(this.editableAmount);
    const amount = Number.isFinite(parsedAmount) && parsedAmount >= 0 ? parsedAmount : (item.amount ?? 0);
    const actualDate = this.editableActualDate || item.actualDate || item.dueDate;
    const isFinalOccurrence = this.isFinalOccurrence;
    this.confirmingItem = null;
    this.editableAmount = '';
    this.editableActualDate = '';
    this.isFinalOccurrence = false;

    this.api.updateChecklistStatus(item.id, { status: 'Done', notes: `Cumplido ${actualDate}`, amount, actualDate, isFinalOccurrence }).subscribe({
      next: () => {
        this.notification = { type: 'success', message: `Checklist actualizado para ${this.getSourceLabel(item.sourceType).toLowerCase()}.` };
        this.load();
      },
      error: (err: any) => {
        this.notification = { type: 'error', message: err?.error?.message || 'No fue posible actualizar el checklist.' };
      }
    });
  }

  getSourceLabel(sourceType: string): string {
    return sourceType === 'Expense' ? 'Egreso' : 'Ingreso';
  }

  getSourceClass(sourceType: string): string {
    return sourceType === 'Expense' ? 'expense' : 'income';
  }

  getStatusLabel(status: string): string {
    switch (status) {
      case 'Done': return 'Listo';
      case 'Partial': return 'Parcial';
      case 'Skipped': return 'Pospuesto';
      default: return 'Pendiente';
    }
  }

  getConcept(item: any): string {
    return item?.concept || item?.notes || 'Movimiento financiero';
  }

  getDetailLine(item: any): string {
    const parts = [item?.dueDate, this.getStatusLabel(item?.status)];
    if (item?.actualDate && item.actualDate !== item.dueDate) {
      parts.push(`Real ${item.actualDate}`);
    }
    if (item?.notes && item.notes !== item.concept) {
      parts.push(item.notes);
    }
    return parts.filter(Boolean).join(' · ');
  }

  getViewDetails(item: any): { label: string; value: string; }[] {
    return [
      { label: 'Tipo', value: this.getSourceLabel(item?.sourceType) },
      { label: 'Concepto', value: this.getConcept(item) },
      { label: 'Valor', value: this.formatCurrency(item?.amount) },
      { label: 'Fecha programada', value: item?.dueDate || 'Sin fecha' },
      { label: 'Fecha real', value: item?.actualDate || 'Sin confirmar' },
      { label: 'Estado', value: this.getStatusLabel(item?.status) },
      { label: 'Identificador', value: item?.id || 'No disponible' },
      { label: 'Origen', value: item?.sourceId || 'No disponible' },
      { label: 'Notas', value: item?.notes || 'Sin notas' }
    ];
  }

  formatCurrency(amount: number | null | undefined): string {
    return new Intl.NumberFormat('es-CO', {
      style: 'currency',
      currency: 'COP',
      maximumFractionDigits: 0
    }).format(amount ?? 0);
  }

  private toInputDate(date: Date): string {
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }

  private showNotification(type: 'success' | 'error', message: string): void {
    this.notification = { type, message };
    if (this.notificationTimer) {
      window.clearTimeout(this.notificationTimer);
    }
    this.notificationTimer = window.setTimeout(() => {
      this.notification = null;
      this.notificationTimer = null;
    }, 5000);
  }

  private getErrorMessage(err: any, fallback: string): string {
    return err?.error?.message || err?.error?.title || err?.message || fallback;
  }
}
