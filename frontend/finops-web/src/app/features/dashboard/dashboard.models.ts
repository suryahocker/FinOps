import { JournalStatus } from '@core/models/enums';
import { PendingApproval } from '../accounting/journal.models';

export interface Kpi {
  key: string;
  title: string;
  amount: number;
  changePercent: number | null;
  increaseIsFavourable: boolean;
}

export interface MonthlyMovement {
  month: string;
  revenue: number;
  expenses: number;
}

export interface ExpenseCategory {
  accountCode: string;
  label: string;
  amount: number;
}

export interface LedgerTransaction {
  journalId: number;
  journalNumber: string;
  journalDate: string;
  description: string;
  accountId: number;
  accountCode: string;
  accountName: string;
  amount: number;
  status: JournalStatus;
}

export interface DashboardSummary {
  periodLabel: string;
  currencyCode: string;
  kpis: Kpi[];
  monthlyMovements: MonthlyMovement[];
  expenseBreakdown: ExpenseCategory[];
  recentTransactions: LedgerTransaction[];
  pendingApprovals: PendingApproval[];
}
