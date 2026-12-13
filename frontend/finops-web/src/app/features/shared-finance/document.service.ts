import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { PagedResult } from '@core/models/paged-result';
import { ApiService, QueryParams } from '@core/services/api.service';

import {
  BillDetail,
  BillListItem,
  InvoiceDetail,
  InvoiceListItem,
  SaveBillRequest,
  SaveInvoiceRequest,
  VoidRequest,
} from './finance.models';

@Injectable({ providedIn: 'root' })
export class InvoiceService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<InvoiceListItem>> {
    return this.api.get<PagedResult<InvoiceListItem>>(ApiPaths.invoices.base, params);
  }

  get(id: number): Observable<InvoiceDetail> {
    return this.api.get<InvoiceDetail>(ApiPaths.invoices.byId(id));
  }

  create(request: SaveInvoiceRequest): Observable<InvoiceDetail> {
    return this.api.post<InvoiceDetail>(ApiPaths.invoices.base, request);
  }

  update(id: number, request: SaveInvoiceRequest): Observable<InvoiceDetail> {
    return this.api.put<InvoiceDetail>(ApiPaths.invoices.byId(id), request);
  }

  deleteDraft(id: number, rowVersion: string): Observable<void> {
    return this.api.delete<void>(ApiPaths.invoices.byId(id), { rowVersion });
  }

  /** Posts debit Accounts Receivable and credit the revenue account on each line. */
  issue(id: number, rowVersion: string): Observable<InvoiceDetail> {
    return this.api.post<InvoiceDetail>(ApiPaths.invoices.issue(id), { rowVersion });
  }

  void(id: number, request: VoidRequest): Observable<InvoiceDetail> {
    return this.api.post<InvoiceDetail>(ApiPaths.invoices.void(id), request);
  }
}

@Injectable({ providedIn: 'root' })
export class BillService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<BillListItem>> {
    return this.api.get<PagedResult<BillListItem>>(ApiPaths.bills.base, params);
  }

  get(id: number): Observable<BillDetail> {
    return this.api.get<BillDetail>(ApiPaths.bills.byId(id));
  }

  create(request: SaveBillRequest): Observable<BillDetail> {
    return this.api.post<BillDetail>(ApiPaths.bills.base, request);
  }

  update(id: number, request: SaveBillRequest): Observable<BillDetail> {
    return this.api.put<BillDetail>(ApiPaths.bills.byId(id), request);
  }

  deleteDraft(id: number, rowVersion: string): Observable<void> {
    return this.api.delete<void>(ApiPaths.bills.byId(id), { rowVersion });
  }

  /** Posts debit the expense account on each line and credit Accounts Payable. */
  receive(id: number, rowVersion: string): Observable<BillDetail> {
    return this.api.post<BillDetail>(ApiPaths.bills.receive(id), { rowVersion });
  }

  void(id: number, request: VoidRequest): Observable<BillDetail> {
    return this.api.post<BillDetail>(ApiPaths.bills.void(id), request);
  }
}
