/**
 * Mirrors the backend enums. They are declared here rather than fetched: they change once a
 * year, and a lookup round trip on every page load is not worth it.
 */
export enum AccountType {
  Asset = 1,
  Liability = 2,
  Equity = 3,
  Revenue = 4,
  Expense = 5,
}

export enum NormalBalance {
  Debit = 0,
  Credit = 1,
}

export enum JournalStatus {
  Draft = 0,
  Submitted = 1,
  Approved = 2,
  Posted = 3,
}

export enum JournalSource {
  Manual = 0,
  Reversal = 1,
  CustomerInvoice = 2,
  VendorBill = 3,
  Payment = 4,
  BankTransaction = 5,
  Receipt = 6,
}

export enum FiscalPeriodStatus {
  Open = 0,
  Closed = 1,
}

export const accountTypeLabels: Record<AccountType, string> = {
  [AccountType.Asset]: 'Asset',
  [AccountType.Liability]: 'Liability',
  [AccountType.Equity]: 'Equity',
  [AccountType.Revenue]: 'Revenue',
  [AccountType.Expense]: 'Expense',
};

export const accountTypeCodeRanges: Record<AccountType, string> = {
  [AccountType.Asset]: '1000-1999',
  [AccountType.Liability]: '2000-2999',
  [AccountType.Equity]: '3000-3999',
  [AccountType.Revenue]: '4000-4999',
  [AccountType.Expense]: '5000-6999',
};

export const journalStatusLabels: Record<JournalStatus, string> = {
  [JournalStatus.Draft]: 'Draft',
  [JournalStatus.Submitted]: 'Submitted',
  [JournalStatus.Approved]: 'Approved',
  [JournalStatus.Posted]: 'Posted',
};

export const journalSourceLabels: Record<JournalSource, string> = {
  [JournalSource.Manual]: 'Manual',
  [JournalSource.Reversal]: 'Reversal',
  [JournalSource.CustomerInvoice]: 'Customer invoice',
  [JournalSource.VendorBill]: 'Vendor bill',
  [JournalSource.Payment]: 'Payment',
  [JournalSource.BankTransaction]: 'Bank transaction',
  [JournalSource.Receipt]: 'Receipt',
};

export const accountTypeOptions = Object.values(AccountType)
  .filter((value): value is AccountType => typeof value === 'number')
  .map((value) => ({ value, label: accountTypeLabels[value], range: accountTypeCodeRanges[value] }));

export const journalStatusOptions = Object.values(JournalStatus)
  .filter((value): value is JournalStatus => typeof value === 'number')
  .map((value) => ({ value, label: journalStatusLabels[value] }));
