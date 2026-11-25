import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { ApiService } from '@core/services/api.service';

import { ProfitAndLoss, TrialBalance } from './report.models';

@Injectable({ providedIn: 'root' })
export class ReportService {
  private readonly api = inject(ApiService);

  trialBalance(asOfDate: string): Observable<TrialBalance> {
    return this.api.get<TrialBalance>(ApiPaths.reports.trialBalance, { asOfDate });
  }

  profitAndLoss(fromDate: string, toDate: string): Observable<ProfitAndLoss> {
    return this.api.get<ProfitAndLoss>(ApiPaths.reports.profitAndLoss, { fromDate, toDate });
  }
}
