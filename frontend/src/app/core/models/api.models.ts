export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  userId: string;
  fullName: string;
  roles: string[];
}

export interface KpiCard {
  title: string;
  value: string;
  variant: string;
}

export interface DashboardSummary {
  totalIncome: number;
  totalExpense: number;
  netBalance: number;
  pendingIncome: number;
  pendingExpense: number;
  savings: number;
  periodCards: DashboardPeriodCard[];
  kpis: KpiCard[];
  monthlyTrend: { label: string; income: number; expense: number; }[];
  upcomingMovements: { id: string; movementType: string; concept: string; amount: number; scheduledDate: string; status: string; }[];
  movementDetails: DashboardMovementDetail[];
}

export interface DashboardPeriodCard {
  kind: string;
  title: string;
  subtitle: string;
  from: string;
  to: string;
  income: number;
  expense: number;
  balance: number;
  pendingIncome: number;
  pendingExpense: number;
  isProjected: boolean;
}

export interface DashboardMovementDetail {
  id: string;
  movementType: string;
  concept: string;
  scheduledDate: string;
  actualDate?: string | null;
  amount: number;
  status: string;
  notes: string;
}
