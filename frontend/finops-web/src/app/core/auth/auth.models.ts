import { RoleName } from '../constants/roles';

export interface CurrentUser {
  id: string;
  email: string;
  fullName: string;
  roles: RoleName[];
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  user: CurrentUser;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface StoredSession {
  token: string;
  expiresAtUtc: string;
  user: CurrentUser;
}
