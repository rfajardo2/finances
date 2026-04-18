import { Component, OnInit } from '@angular/core';
import { FormBuilder } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';

@Component({
  selector: 'app-categories-page',
  standalone: false,
  templateUrl: './categories-page.component.html',
  styleUrls: ['./feature-pages.scss']
})
export class CategoriesPageComponent implements OnInit {
  incomeCategories: any[] = [];
  expenseCategories: any[] = [];
  readonly form = this.fb.group({ name: [''], description: [''], color: ['#0ea5e9'], icon: ['wallet'], displayOrder: [1], type: ['income'] });
  constructor(private readonly api: ApiService, private readonly fb: FormBuilder) {}
  ngOnInit(): void { this.load(); }
  load(): void { this.api.getIncomeCategories().subscribe((r: any) => this.incomeCategories = r.data); this.api.getExpenseCategories().subscribe((r: any) => this.expenseCategories = r.data); }
  save(): void { const payload = this.form.getRawValue(); const request = payload.type === 'income' ? this.api.createIncomeCategory(payload) : this.api.createExpenseCategory(payload); request.subscribe(() => this.load()); }
}
