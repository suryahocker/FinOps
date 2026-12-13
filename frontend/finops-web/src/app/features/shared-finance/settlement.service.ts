import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { PagedResult } from '@core/models/paged-result';
import { ApiService, QueryParams } from '@core/services/api.service';

import {
  PaymentDetail,
  PaymentListItem,
  PendingPayment,
  ReceiptAllocationRequest,
  ReceiptDetail,
  ReceiptListItem,
  RecordReceiptRequest,
  RejectRequest,
  SavePaymentRequest,
  VoidRequest,
} from './finance.models';

@Injectable({ providedIn: 'root' })
export class ReceiptService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<ReceiptListItem>> {
    return this.api.get<PagedResult<ReceiptListItem>>(ApiPaths.receipts.base, params);
  }

  get(id: number): Observable<ReceiptDetail> {
    return this.api.get<ReceiptDetail>(ApiPaths.receipts.byId(id));
  }

  /** Records and posts the receipt in one call. */
  record(request: RecordReceiptRequest): Observable<ReceiptDetail> {
    return this.api.post<ReceiptDetail>(ApiPaths.receipts.base, request);
  }

  allocate(id: number, request: ReceiptAllocationRequest): Observable<ReceiptDetail> {
    return this.api.post<ReceiptDetail>(ApiPaths.receipts.allocations(id), request);
  }

  removeAllocation(id: number, allocationId: number): Observable<ReceiptDetail> {
    return this.api.delete<ReceiptDetail>(ApiPaths.receipts.allocationById(id, allocationId));
  }

  void(id: number, request: VoidRequest): Observable<ReceiptDetail> {
    return this.api.post<ReceiptDetail>(ApiPaths.receipts.void(id), request);
  }
}

/**
 * Payments follow the journal pattern: every state transition is its own call, so a status is
 * never changed by an update.
 */
@Injectable({ providedIn: 'root' })
export class PaymentService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<PaymentListItem>> {
    return this.api.get<PagedResult<PaymentListItem>>(ApiPaths.payments.base, params);
  }

  get(id: number): Observable<PaymentDetail> {
    return this.api.get<PaymentDetail>(ApiPaths.payments.byId(id));
  }

  create(request: SavePaymentRequest): Observable<PaymentDetail> {
    return this.api.post<PaymentDetail>(ApiPaths.payments.base, request);
  }

  update(id: number, request: SavePaymentRequest): Observable<PaymentDetail> {
    return this.api.put<PaymentDetail>(ApiPaths.payments.byId(id), request);
  }

  deleteDraft(id: number, rowVersion: string): Observable<void> {
    return this.api.delete<void>(ApiPaths.payments.byId(id), { rowVersion });
  }

  submit(id: number, rowVersion: string): Observable<PaymentDetail> {
    return this.api.post<PaymentDetail>(ApiPaths.payments.submit(id), { rowVersion });
  }

  approve(id: number, rowVersion: string): Observable<PaymentDetail> {
    return this.api.post<PaymentDetail>(ApiPaths.payments.approve(id), { rowVersion });
  }

  reject(id: number, request: RejectRequest): Observable<PaymentDetail> {
    return this.api.post<PaymentDetail>(ApiPaths.payments.reject(id), request);
  }

  post(id: number, rowVersion: string): Observable<PaymentDetail> {
    return this.api.post<PaymentDetail>(ApiPaths.payments.post(id), { rowVersion });
  }

  void(id: number, request: VoidRequest): Observable<PaymentDetail> {
    return this.api.post<PaymentDetail>(ApiPaths.payments.void(id), request);
  }

  pendingApprovals(): Observable<PendingPayment[]> {
    return this.api.get<PendingPayment[]>(ApiPaths.payments.pending);
  }
}
