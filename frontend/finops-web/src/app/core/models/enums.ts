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

export enum DocumentStatus {
  Draft = 0,
  Issued = 1,
  PartiallyPaid = 2,
  Paid = 3,
  Voided = 4,
}

export enum PaymentStatus {
  Draft = 0,
  Submitted = 1,
  Approved = 2,
  Posted = 3,
  Voided = 4,
}

/** A receipt or bank transaction is posted the moment it is recorded. */
export enum PostingStatus {
  Posted = 0,
  Voided = 1,
}

export enum BankTransactionType {
  Deposit = 1,
  Withdrawal = 2,
  Transfer = 3,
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

export const documentStatusLabels: Record<DocumentStatus, string> = {
  [DocumentStatus.Draft]: 'Draft',
  [DocumentStatus.Issued]: 'Issued',
  [DocumentStatus.PartiallyPaid]: 'Partially paid',
  [DocumentStatus.Paid]: 'Paid',
  [DocumentStatus.Voided]: 'Voided',
};

export const paymentStatusLabels: Record<PaymentStatus, string> = {
  [PaymentStatus.Draft]: 'Draft',
  [PaymentStatus.Submitted]: 'Submitted',
  [PaymentStatus.Approved]: 'Approved',
  [PaymentStatus.Posted]: 'Posted',
  [PaymentStatus.Voided]: 'Voided',
};

export const postingStatusLabels: Record<PostingStatus, string> = {
  [PostingStatus.Posted]: 'Posted',
  [PostingStatus.Voided]: 'Voided',
};

export const bankTransactionTypeLabels: Record<BankTransactionType, string> = {
  [BankTransactionType.Deposit]: 'Deposit',
  [BankTransactionType.Withdrawal]: 'Withdrawal',
  [BankTransactionType.Transfer]: 'Transfer',
};

export const documentStatusOptions = Object.values(DocumentStatus)
  .filter((value): value is DocumentStatus => typeof value === 'number')
  .map((value) => ({ value, label: documentStatusLabels[value] }));

export const paymentStatusOptions = Object.values(PaymentStatus)
  .filter((value): value is PaymentStatus => typeof value === 'number')
  .map((value) => ({ value, label: paymentStatusLabels[value] }));

export const accountTypeOptions = Object.values(AccountType)
  .filter((value): value is AccountType => typeof value === 'number')
  .map((value) => ({ value, label: accountTypeLabels[value], range: accountTypeCodeRanges[value] }));

export const journalStatusOptions = Object.values(JournalStatus)
  .filter((value): value is JournalStatus => typeof value === 'number')
  .map((value) => ({ value, label: journalStatusLabels[value] }));
