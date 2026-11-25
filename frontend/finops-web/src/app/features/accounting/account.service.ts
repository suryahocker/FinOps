import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { AccountType } from '@core/models/enums';
import { LookupItem } from '@core/models/lookup-item';
import { PagedResult } from '@core/models/paged-result';
import { ApiService, QueryParams } from '@core/services/api.service';

import { Account, AccountListItem, SaveAccountRequest } from './account.models';

@Injectable({ providedIn: 'root' })
export class AccountService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<AccountListItem>> {
    return this.api.get<PagedResult<AccountListItem>>(ApiPaths.accounts.base, params);
  }

  get(id: number): Observable<Account> {
    return this.api.get<Account>(ApiPaths.accounts.byId(id));
  }

  create(request: SaveAccountRequest): Observable<Account> {
    return this.api.post<Account>(ApiPaths.accounts.base, request);
  }

  update(id: number, request: SaveAccountRequest): Observable<Account> {
    return this.api.put<Account>(ApiPaths.accounts.byId(id), request);
  }

  setActive(id: number, isActive: boolean): Observable<Account> {
    return this.api.post<Account>(
      isActive ? ApiPaths.accounts.activate(id) : ApiPaths.accounts.deactivate(id),
    );
  }

  /** Slim lookup used by the journal line editor and the ledger filter. */
  lookup(search: string, type?: AccountType): Observable<LookupItem[]> {
    return this.api.get<LookupItem[]>(ApiPaths.accounts.lookup, { q: search, type });
  }
}
