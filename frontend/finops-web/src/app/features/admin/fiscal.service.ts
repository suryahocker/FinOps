import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { ApiService } from '@core/services/api.service';

import { FiscalPeriod, FiscalYear } from './admin.models';

@Injectable({ providedIn: 'root' })
export class FiscalService {
  private readonly api = inject(ApiService);

  listYears(): Observable<FiscalYear[]> {
    return this.api.get<FiscalYear[]>(ApiPaths.fiscal.years);
  }

  createYear(year: number): Observable<FiscalYear> {
    return this.api.post<FiscalYear>(ApiPaths.fiscal.years, { year });
  }

  listPeriods(fiscalYearId: number): Observable<FiscalPeriod[]> {
    return this.api.get<FiscalPeriod[]>(ApiPaths.fiscal.periodsOfYear(fiscalYearId));
  }

  /** Returns null when today falls outside every configured period. */
  getCurrentPeriod(): Observable<FiscalPeriod | null> {
    return this.api.get<FiscalPeriod | null>(ApiPaths.fiscal.currentPeriod);
  }

  closePeriod(periodId: number): Observable<FiscalPeriod> {
    return this.api.post<FiscalPeriod>(ApiPaths.fiscal.closePeriod(periodId));
  }

  reopenPeriod(periodId: number, reason: string): Observable<FiscalPeriod> {
    return this.api.post<FiscalPeriod>(ApiPaths.fiscal.reopenPeriod(periodId), { reason });
  }
}
