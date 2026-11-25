import { NormalBalance } from '@core/models/enums';
import { PagedResult } from '@core/models/paged-result';

export interface LedgerRow {
  journalId: number;
  journalNumber: string;
  journalDate: string;
  description: string;
  reference: string | null;
  debit: number;
  credit: number;
  runningBalance: number;
}

export interface LedgerResult {
  accountId: number;
  accountCode: string;
  accountName: string;
  normalBalance: NormalBalance;
  fromDate: string | null;
  toDate: string | null;
  openingBalance: number;
  totalDebit: number;
  totalCredit: number;
  closingBalance: number;
  rows: PagedResult<LedgerRow>;
}
