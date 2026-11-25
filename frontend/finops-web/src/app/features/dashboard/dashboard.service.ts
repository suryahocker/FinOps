import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { ApiService } from '@core/services/api.service';

import { DashboardSummary } from './dashboard.models';

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly api = inject(ApiService);

  /** One request for the whole dashboard, matching the single server-side aggregate. */
  getSummary(): Observable<DashboardSummary> {
    return this.api.get<DashboardSummary>(ApiPaths.dashboard);
  }
}
