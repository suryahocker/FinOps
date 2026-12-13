import {
  BankTransactionType,
  DocumentStatus,
  PaymentStatus,
  PostingStatus,
} from '@core/models/enums';

/** Mirrors DocumentLineDto: the line shape shared by invoices and bills. */
export interface DocumentLine {
  id: number;
  lineNumber: number;
  accountId: number;
  accountCode: string;
  accountName: string;
  description: string;
  quantity: number;
  unitPrice: number;
  amount: number;
}

export interface SaveDocumentLine {
  accountId: number;
  description: string;
  quantity: number;
  unitPrice: number;
}

export interface VoidRequest {
  reason: string;
  reversalDate?: string | null;
  rowVersion?: string | null;
}

export interface RejectRequest {
  reason: string;
  rowVersion?: string | null;
}

export interface DocumentCommandRequest {
  rowVersion?: string | null;
}

/** A document still awaiting settlement, used by the allocation grids. */
export interface OpenDocument {
  id: number;
  documentNumber: string;
  documentDate: string;
  dueDate: string;
  totalAmount: number;
  allocatedAmount: number;
  outstandingAmount: number;
  isOverdue: boolean;
}

export interface PartyContact {
  contactName: string | null;
  email: string | null;
  phone: string | null;
  addressLine1: string | null;
  addressLine2: string | null;
  city: string | null;
  region: string | null;
  postalCode: string | null;
  country: string | null;
}

export interface PartyBalance {
  partyId: number;
  code: string;
  name: string;
  totalOutstanding: number;
  overdueAmount: number;
  openDocumentCount: number;
}

export interface Customer {
  id: number;
  customerCode: string;
  name: string;
  paymentTermDays: number;
  isActive: boolean;
  contact: PartyContact;
}

export interface CustomerListItem {
  id: number;
  customerCode: string;
  name: string;
  paymentTermDays: number;
  email: string | null;
  isActive: boolean;
  outstandingAmount: number;
}

export interface Vendor {
  id: number;
  vendorCode: string;
  name: string;
  paymentTermDays: number;
  isActive: boolean;
  contact: PartyContact;
}

export interface VendorListItem {
  id: number;
  vendorCode: string;
  name: string;
  paymentTermDays: number;
  email: string | null;
  isActive: boolean;
  outstandingAmount: number;
}

export interface SavePartyRequest {
  name: string;
  paymentTermDays: number;
  contact: Partial<PartyContact>;
}

export interface SaveCustomerRequest extends SavePartyRequest {
  customerCode: string;
}

export interface SaveVendorRequest extends SavePartyRequest {
  vendorCode: string;
}

export interface InvoiceListItem {
  id: number;
  documentNumber: string;
  customerId: number;
  customerName: string;
  documentDate: string;
  dueDate: string;
  description: string;
  totalAmount: number;
  allocatedAmount: number;
  outstandingAmount: number;
  status: DocumentStatus;
  isOverdue: boolean;
}

export interface InvoiceDetail {
  id: number;
  documentNumber: string;
  customerId: number;
  customerCode: string;
  customerName: string;
  documentDate: string;
  dueDate: string;
  fiscalPeriodId: number;
  description: string;
  reference: string | null;
  totalAmount: number;
  allocatedAmount: number;
  outstandingAmount: number;
  status: DocumentStatus;
  journalId: number | null;
  journalNumber: string | null;
  voidReason: string | null;
  createdByName: string | null;
  createdAtUtc: string;
  rowVersion: string;
  lines: DocumentLine[];
}

export interface SaveInvoiceRequest {
  customerId: number;
  documentDate: string;
  dueDate: string;
  description: string;
  reference: string | null;
  rowVersion?: string | null;
  lines: SaveDocumentLine[];
}

export interface BillListItem {
  id: number;
  documentNumber: string;
  vendorId: number;
  vendorName: string;
  documentDate: string;
  dueDate: string;
  description: string;
  totalAmount: number;
  allocatedAmount: number;
  outstandingAmount: number;
  status: DocumentStatus;
  isOverdue: boolean;
}

export interface BillDetail {
  id: number;
  documentNumber: string;
  vendorId: number;
  vendorCode: string;
  vendorName: string;
  documentDate: string;
  dueDate: string;
  fiscalPeriodId: number;
  description: string;
  reference: string | null;
  totalAmount: number;
  allocatedAmount: number;
  outstandingAmount: number;
  status: DocumentStatus;
  journalId: number | null;
  journalNumber: string | null;
  voidReason: string | null;
  createdByName: string | null;
  createdAtUtc: string;
  rowVersion: string;
  lines: DocumentLine[];
}

export interface SaveBillRequest {
  vendorId: number;
  documentDate: string;
  dueDate: string;
  description: string;
  reference: string | null;
  rowVersion?: string | null;
  lines: SaveDocumentLine[];
}

export interface ReceiptAllocation {
  id: number;
  customerInvoiceId: number;
  invoiceNumber: string;
  invoiceDate: string;
  dueDate: string;
  invoiceTotal: number;
  allocatedAmount: number;
}

export interface ReceiptListItem {
  id: number;
  receiptNumber: string;
  customerId: number;
  customerName: string;
  receiptDate: string;
  bankAccountName: string;
  amount: number;
  allocatedAmount: number;
  unallocatedAmount: number;
  status: PostingStatus;
}

export interface ReceiptDetail {
  id: number;
  receiptNumber: string;
  customerId: number;
  customerCode: string;
  customerName: string;
  receiptDate: string;
  fiscalPeriodId: number;
  bankAccountId: number;
  bankAccountName: string;
  amount: number;
  allocatedAmount: number;
  unallocatedAmount: number;
  status: PostingStatus;
  journalId: number | null;
  journalNumber: string | null;
  reference: string | null;
  notes: string | null;
  voidReason: string | null;
  createdByName: string | null;
  createdAtUtc: string;
  rowVersion: string;
  allocations: ReceiptAllocation[];
}

export interface ReceiptAllocationRequest {
  customerInvoiceId: number;
  amount: number;
}

export interface RecordReceiptRequest {
  customerId: number;
  receiptDate: string;
  bankAccountId: number;
  amount: number;
  reference: string | null;
  notes: string | null;
  allocations: ReceiptAllocationRequest[];
}

export interface PaymentAllocation {
  id: number;
  vendorBillId: number;
  billNumber: string;
  billDate: string;
  dueDate: string;
  billTotal: number;
  billOutstanding: number;
  allocatedAmount: number;
}

export interface PaymentListItem {
  id: number;
  paymentNumber: string;
  vendorId: number;
  vendorName: string;
  paymentDate: string;
  bankAccountName: string;
  amount: number;
  status: PaymentStatus;
  createdByName: string | null;
}

export interface PaymentDetail {
  id: number;
  paymentNumber: string;
  vendorId: number;
  vendorCode: string;
  vendorName: string;
  paymentDate: string;
  fiscalPeriodId: number;
  periodLabel: string;
  periodIsOpen: boolean;
  bankAccountId: number;
  bankAccountName: string;
  amount: number;
  status: PaymentStatus;
  journalId: number | null;
  journalNumber: string | null;
  reference: string | null;
  notes: string | null;
  rejectionReason: string | null;
  voidReason: string | null;
  createdByName: string | null;
  createdAtUtc: string;
  submittedByName: string | null;
  submittedAtUtc: string | null;
  approvedByName: string | null;
  approvedAtUtc: string | null;
  postedByName: string | null;
  postedAtUtc: string | null;
  rowVersion: string;
  allocations: PaymentAllocation[];
}

export interface PendingPayment {
  id: number;
  paymentNumber: string;
  vendorName: string;
  paymentDate: string;
  amount: number;
  submittedByName: string | null;
  submittedAtUtc: string | null;
}

export interface PaymentAllocationRequest {
  vendorBillId: number;
  amount: number;
}

export interface SavePaymentRequest {
  vendorId: number;
  paymentDate: string;
  bankAccountId: number;
  reference: string | null;
  notes: string | null;
  rowVersion?: string | null;
  allocations: PaymentAllocationRequest[];
}

export interface BankAccount {
  id: number;
  accountName: string;
  accountNumber: string;
  bankName: string;
  ledgerAccountId: number;
  ledgerAccountCode: string;
  ledgerAccountName: string;
  isActive: boolean;
}

export interface BankAccountListItem {
  id: number;
  accountName: string;
  accountNumber: string;
  bankName: string;
  ledgerAccountCode: string;
  isActive: boolean;
  balance: number;
}

export interface BankBalance {
  bankAccountId: number;
  accountName: string;
  balance: number;
  asOfDate: string;
}

export interface SaveBankAccountRequest {
  accountName: string;
  accountNumber: string;
  bankName: string;
  ledgerAccountId: number;
}

export interface BankTransaction {
  id: number;
  bankAccountId: number;
  bankAccountName: string;
  transactionDate: string;
  transactionType: BankTransactionType;
  amount: number;
  signedAmount: number;
  description: string;
  reference: string | null;
  counterAccountId: number | null;
  counterAccountCode: string | null;
  counterAccountName: string | null;
  counterBankAccountId: number | null;
  counterBankAccountName: string | null;
  status: PostingStatus;
  journalId: number | null;
  journalNumber: string | null;
  voidReason: string | null;
  rowVersion: string;
}

export interface RecordBankMovementRequest {
  bankAccountId: number;
  transactionDate: string;
  transactionType: BankTransactionType;
  amount: number;
  description: string;
  reference: string | null;
  counterAccountId: number;
}

export interface RecordBankTransferRequest {
  fromBankAccountId: number;
  toBankAccountId: number;
  transactionDate: string;
  amount: number;
  description: string;
  reference: string | null;
}

export interface AgingRow {
  partyId: number;
  partyCode: string;
  partyName: string;
  current: number;
  days0To30: number;
  days31To60: number;
  days61To90: number;
  over90: number;
  total: number;
}

export interface AgingReport {
  asOfDate: string;
  rows: AgingRow[];
  totals: AgingRow;
}
