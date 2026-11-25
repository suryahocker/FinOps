import { AccountType } from '@core/models/enums';

export interface TrialBalanceRow {
  accountId: number;
  accountCode: string;
  accountName: string;
  accountType: AccountType;
  debit: number;
  credit: number;
}

export interface TrialBalance {
  asOfDate: string;
  rows: TrialBalanceRow[];
  totalDebit: number;
  totalCredit: number;
  isBalanced: boolean;
}

export interface ProfitAndLossRow {
  accountId: number;
  accountCode: string;
  accountName: string;
  amount: number;
}

export interface ProfitAndLoss {
  fromDate: string;
  toDate: string;
  revenue: ProfitAndLossRow[];
  expenses: ProfitAndLossRow[];
  totalRevenue: number;
  totalExpenses: number;
  netProfit: number;
}
