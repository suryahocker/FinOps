import { JournalSource, JournalStatus } from '@core/models/enums';

export interface JournalLine {
  id: number;
  lineNumber: number;
  accountId: number;
  accountCode: string;
  accountName: string;
  debit: number;
  credit: number;
  description: string | null;
}

export interface JournalListItem {
  id: number;
  journalNumber: string;
  journalDate: string;
  description: string;
  reference: string | null;
  status: JournalStatus;
  source: JournalSource;
  amount: number;
  createdByName: string | null;
  isReversed: boolean;
}

export interface JournalDetail {
  id: number;
  journalNumber: string;
  journalDate: string;
  fiscalPeriodId: number;
  periodLabel: string;
  periodIsOpen: boolean;
  description: string;
  reference: string | null;
  status: JournalStatus;
  source: JournalSource;
  totalDebit: number;
  totalCredit: number;
  isBalanced: boolean;
  createdByName: string | null;
  createdAtUtc: string;
  submittedByName: string | null;
  submittedAtUtc: string | null;
  approvedByName: string | null;
  approvedAtUtc: string | null;
  postedByName: string | null;
  postedAtUtc: string | null;
  rejectionReason: string | null;
  reversalReason: string | null;
  reversalOfJournalId: number | null;
  reversalOfJournalNumber: string | null;
  reversedByJournalId: number | null;
  reversedByJournalNumber: string | null;
  rowVersion: string;
  lines: JournalLine[];
}

export interface PendingApproval {
  id: number;
  journalNumber: string;
  description: string;
  submittedByName: string | null;
  submittedAtUtc: string | null;
  amount: number;
}

export interface JournalAuditEntry {
  id: number;
  action: string;
  userName: string;
  timestampUtc: string;
  details: string | null;
}

export interface SaveJournalLineRequest {
  accountId: number;
  debit: number;
  credit: number;
  description: string | null;
}

export interface SaveJournalRequest {
  journalDate: string;
  description: string;
  reference: string | null;
  rowVersion?: string | null;
  lines: SaveJournalLineRequest[];
}
