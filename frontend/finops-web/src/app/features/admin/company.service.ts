import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { ApiService } from '@core/services/api.service';

import { Company, UpdateCompanyRequest } from './admin.models';

@Injectable({ providedIn: 'root' })
export class CompanyService {
  private readonly api = inject(ApiService);

  get(): Observable<Company> {
    return this.api.get<Company>(ApiPaths.company);
  }

  update(request: UpdateCompanyRequest): Observable<Company> {
    return this.api.put<Company>(ApiPaths.company, request);
  }
}
