import { AccountType, NormalBalance } from '@core/models/enums';

export interface Account {
  id: number;
  accountCode: string;
  name: string;
  accountType: AccountType;
  normalBalance: NormalBalance;
  description: string | null;
  parentAccountId: number | null;
  isActive: boolean;
}

export interface AccountListItem {
  id: number;
  accountCode: string;
  name: string;
  accountType: AccountType;
  normalBalance: NormalBalance;
  isActive: boolean;
}

export interface SaveAccountRequest {
  accountCode: string;
  name: string;
  accountType: AccountType;
  description: string | null;
}
