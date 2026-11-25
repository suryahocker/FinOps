import { FiscalPeriodStatus } from '@core/models/enums';
import { RoleName } from '@core/constants/roles';

export interface Company {
  id: number;
  name: string;
  legalName: string;
  taxId: string | null;
  email: string | null;
  phone: string | null;
  baseCurrencyCode: string;
  fiscalYearStartMonth: number;
  addressLine1: string | null;
  addressLine2: string | null;
  city: string | null;
  region: string | null;
  postalCode: string | null;
  country: string | null;
}

export type UpdateCompanyRequest = Omit<Company, 'id' | 'baseCurrencyCode'>;

export interface FiscalYear {
  id: number;
  year: number;
  startDate: string;
  endDate: string;
  openPeriodCount: number;
  closedPeriodCount: number;
}

export interface FiscalPeriod {
  id: number;
  fiscalYearId: number;
  year: number;
  periodNumber: number;
  label: string;
  startDate: string;
  endDate: string;
  status: FiscalPeriodStatus;
  closedBy: string | null;
  closedAtUtc: string | null;
}

export interface User {
  id: string;
  email: string;
  fullName: string;
  isActive: boolean;
  lastLoginAtUtc: string | null;
  roles: RoleName[];
}

export interface CreateUserRequest {
  email: string;
  fullName: string;
  password: string;
  roles: RoleName[];
}

export interface AuditLogEntry {
  id: number;
  userId: string | null;
  userName: string;
  action: string;
  entityType: string;
  entityId: string;
  oldValues: string | null;
  newValues: string | null;
  ipAddress: string | null;
  timestampUtc: string;
}
