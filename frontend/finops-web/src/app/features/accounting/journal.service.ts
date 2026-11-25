import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { PagedResult } from '@core/models/paged-result';
import { ApiService, QueryParams } from '@core/services/api.service';

import {
  JournalAuditEntry,
  JournalDetail,
  JournalListItem,
  PendingApproval,
  SaveJournalRequest,
} from './journal.models';

/**
 * Each state transition is its own call, mirroring the API: a status is never changed by an
 * update.
 */
@Injectable({ providedIn: 'root' })
export class JournalService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<JournalListItem>> {
    return this.api.get<PagedResult<JournalListItem>>(ApiPaths.journals.base, params);
  }

  get(id: number): Observable<JournalDetail> {
    return this.api.get<JournalDetail>(ApiPaths.journals.byId(id));
  }

  create(request: SaveJournalRequest): Observable<JournalDetail> {
    return this.api.post<JournalDetail>(ApiPaths.journals.base, request);
  }

  update(id: number, request: SaveJournalRequest): Observable<JournalDetail> {
    return this.api.put<JournalDetail>(ApiPaths.journals.byId(id), request);
  }

  deleteDraft(id: number, rowVersion: string): Observable<void> {
    return this.api.delete<void>(ApiPaths.journals.byId(id), { rowVersion });
  }

  submit(id: number, rowVersion: string): Observable<JournalDetail> {
    return this.api.post<JournalDetail>(ApiPaths.journals.submit(id), { rowVersion });
  }

  approve(id: number, rowVersion: string): Observable<JournalDetail> {
    return this.api.post<JournalDetail>(ApiPaths.journals.approve(id), { rowVersion });
  }

  reject(id: number, reason: string, rowVersion: string): Observable<JournalDetail> {
    return this.api.post<JournalDetail>(ApiPaths.journals.reject(id), { reason, rowVersion });
  }

  post(id: number, rowVersion: string): Observable<JournalDetail> {
    return this.api.post<JournalDetail>(ApiPaths.journals.post(id), { rowVersion });
  }

  /** Returns the newly created reversal, not the original. */
  reverse(
    id: number,
    reversalDate: string,
    reason: string,
    rowVersion: string,
  ): Observable<JournalDetail> {
    return this.api.post<JournalDetail>(ApiPaths.journals.reverse(id), {
      reversalDate,
      reason,
      rowVersion,
    });
  }

  auditTrail(id: number): Observable<JournalAuditEntry[]> {
    return this.api.get<JournalAuditEntry[]>(ApiPaths.journals.audit(id));
  }

  pendingApprovals(): Observable<PendingApproval[]> {
    return this.api.get<PendingApproval[]>(ApiPaths.approvals.pending);
  }
}
