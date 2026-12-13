import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { LookupItem } from '@core/models/lookup-item';
import { PagedResult } from '@core/models/paged-result';
import { ApiService, QueryParams } from '@core/services/api.service';

import {
  AgingReport,
  BankAccount,
  BankAccountListItem,
  BankBalance,
  BankTransaction,
  RecordBankMovementRequest,
  RecordBankTransferRequest,
  SaveBankAccountRequest,
  VoidRequest,
} from './finance.models';

@Injectable({ providedIn: 'root' })
export class BankAccountService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<BankAccountListItem>> {
    return this.api.get<PagedResult<BankAccountListItem>>(ApiPaths.bankAccounts.base, params);
  }

  get(id: number): Observable<BankAccount> {
    return this.api.get<BankAccount>(ApiPaths.bankAccounts.byId(id));
  }

  create(request: SaveBankAccountRequest): Observable<BankAccount> {
    return this.api.post<BankAccount>(ApiPaths.bankAccounts.base, request);
  }

  update(id: number, request: SaveBankAccountRequest): Observable<BankAccount> {
    return this.api.put<BankAccount>(ApiPaths.bankAccounts.byId(id), request);
  }

  setActive(id: number, isActive: boolean): Observable<BankAccount> {
    return this.api.post<BankAccount>(
      isActive ? ApiPaths.bankAccounts.activate(id) : ApiPaths.bankAccounts.deactivate(id),
    );
  }

  lookup(search: string): Observable<LookupItem[]> {
    return this.api.get<LookupItem[]>(ApiPaths.bankAccounts.lookup, { q: search });
  }

  /** Read from the ledger account the bank account posts through. */
  balance(id: number): Observable<BankBalance> {
    return this.api.get<BankBalance>(ApiPaths.bankAccounts.balance(id));
  }
}

@Injectable({ providedIn: 'root' })
export class BankTransactionService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<BankTransaction>> {
    return this.api.get<PagedResult<BankTransaction>>(ApiPaths.bankTransactions.base, params);
  }

  get(id: number): Observable<BankTransaction> {
    return this.api.get<BankTransaction>(ApiPaths.bankTransactions.byId(id));
  }

  recordMovement(request: RecordBankMovementRequest): Observable<BankTransaction> {
    return this.api.post<BankTransaction>(ApiPaths.bankTransactions.base, request);
  }

  recordTransfer(request: RecordBankTransferRequest): Observable<BankTransaction> {
    return this.api.post<BankTransaction>(ApiPaths.bankTransactions.transfer, request);
  }

  void(id: number, request: VoidRequest): Observable<BankTransaction> {
    return this.api.post<BankTransaction>(ApiPaths.bankTransactions.void(id), request);
  }
}

@Injectable({ providedIn: 'root' })
export class AgingService {
  private readonly api = inject(ApiService);

  receivables(asOfDate: string): Observable<AgingReport> {
    return this.api.get<AgingReport>(ApiPaths.aging.receivables, { asOfDate });
  }

  payables(asOfDate: string): Observable<AgingReport> {
    return this.api.get<AgingReport>(ApiPaths.aging.payables, { asOfDate });
  }
}
