import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../core/services/api.service';

@Component({
  selector: 'app-reports-page',
  standalone: false,
  templateUrl: './reports-page.component.html',
  styleUrls: ['./feature-pages.scss']
})
export class ReportsPageComponent implements OnInit {
  report: any;
  from = new Date(new Date().getFullYear(), new Date().getMonth(), 1).toISOString().substring(0, 10);
  to = new Date().toISOString().substring(0, 10);
  constructor(private readonly api: ApiService) {}
  ngOnInit(): void { this.load(); }
  load(): void { this.api.getFinancialReport(this.from, this.to).subscribe((r: any) => this.report = r.data); }
}
