import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { RoleName } from '@core/constants/roles';
import { PagedResult } from '@core/models/paged-result';
import { ApiService, QueryParams } from '@core/services/api.service';

import { CreateUserRequest, User } from './admin.models';

@Injectable({ providedIn: 'root' })
export class UserService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<User>> {
    return this.api.get<PagedResult<User>>(ApiPaths.users.base, params);
  }

  create(request: CreateUserRequest): Observable<User> {
    return this.api.post<User>(ApiPaths.users.base, request);
  }

  updateName(id: string, fullName: string): Observable<User> {
    return this.api.put<User>(ApiPaths.users.byId(id), { fullName });
  }

  setRoles(id: string, roles: RoleName[]): Observable<User> {
    return this.api.put<User>(ApiPaths.users.roles(id), { roles });
  }

  setActive(id: string, isActive: boolean): Observable<User> {
    return this.api.post<User>(
      isActive ? ApiPaths.users.activate(id) : ApiPaths.users.deactivate(id),
    );
  }

  resetPassword(id: string, newPassword: string): Observable<void> {
    return this.api.post<void>(ApiPaths.users.resetPassword(id), { newPassword });
  }
}
