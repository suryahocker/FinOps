import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { ApiService, QueryParams } from '@core/services/api.service';

import { LedgerResult } from './ledger.models';

@Injectable({ providedIn: 'root' })
export class LedgerService {
  private readonly api = inject(ApiService);

  getAccountLedger(params: QueryParams): Observable<LedgerResult> {
    return this.api.get<LedgerResult>(ApiPaths.generalLedger.base, params);
  }
}
