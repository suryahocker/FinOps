import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiPaths } from '@core/constants/api-paths';
import { LookupItem } from '@core/models/lookup-item';
import { PagedResult } from '@core/models/paged-result';
import { ApiService, QueryParams } from '@core/services/api.service';

import {
  Customer,
  CustomerListItem,
  OpenDocument,
  PartyBalance,
  SaveCustomerRequest,
  SaveVendorRequest,
  Vendor,
  VendorListItem,
} from './finance.models';

@Injectable({ providedIn: 'root' })
export class CustomerService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<CustomerListItem>> {
    return this.api.get<PagedResult<CustomerListItem>>(ApiPaths.customers.base, params);
  }

  get(id: number): Observable<Customer> {
    return this.api.get<Customer>(ApiPaths.customers.byId(id));
  }

  create(request: SaveCustomerRequest): Observable<Customer> {
    return this.api.post<Customer>(ApiPaths.customers.base, request);
  }

  update(id: number, request: SaveCustomerRequest): Observable<Customer> {
    return this.api.put<Customer>(ApiPaths.customers.byId(id), request);
  }

  setActive(id: number, isActive: boolean): Observable<Customer> {
    return this.api.post<Customer>(
      isActive ? ApiPaths.customers.activate(id) : ApiPaths.customers.deactivate(id),
    );
  }

  lookup(search: string): Observable<LookupItem[]> {
    return this.api.get<LookupItem[]>(ApiPaths.customers.lookup, { q: search });
  }

  /** Outstanding invoices, which is what the receipt allocation grid lists. */
  openInvoices(id: number): Observable<OpenDocument[]> {
    return this.api.get<OpenDocument[]>(ApiPaths.customers.openInvoices(id));
  }

  balance(id: number): Observable<PartyBalance> {
    return this.api.get<PartyBalance>(ApiPaths.customers.balance(id));
  }
}

@Injectable({ providedIn: 'root' })
export class VendorService {
  private readonly api = inject(ApiService);

  list(params: QueryParams): Observable<PagedResult<VendorListItem>> {
    return this.api.get<PagedResult<VendorListItem>>(ApiPaths.vendors.base, params);
  }

  get(id: number): Observable<Vendor> {
    return this.api.get<Vendor>(ApiPaths.vendors.byId(id));
  }

  create(request: SaveVendorRequest): Observable<Vendor> {
    return this.api.post<Vendor>(ApiPaths.vendors.base, request);
  }

  update(id: number, request: SaveVendorRequest): Observable<Vendor> {
    return this.api.put<Vendor>(ApiPaths.vendors.byId(id), request);
  }

  setActive(id: number, isActive: boolean): Observable<Vendor> {
    return this.api.post<Vendor>(
      isActive ? ApiPaths.vendors.activate(id) : ApiPaths.vendors.deactivate(id),
    );
  }

  lookup(search: string): Observable<LookupItem[]> {
    return this.api.get<LookupItem[]>(ApiPaths.vendors.lookup, { q: search });
  }

  /** Outstanding bills, which is what the payment allocation grid lists. */
  openBills(id: number): Observable<OpenDocument[]> {
    return this.api.get<OpenDocument[]>(ApiPaths.vendors.openBills(id));
  }

  balance(id: number): Observable<PartyBalance> {
    return this.api.get<PartyBalance>(ApiPaths.vendors.balance(id));
  }
}
