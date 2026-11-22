import { PreferredLanguage, UserRole, UserStatus } from './user.model';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresIn: number;
  userId: string;
  tenantId?: string | null;
  email: string;
  role: UserRole;
  preferredLanguage: PreferredLanguage;
}

export interface UserMeResponse {
  id: string;
  tenantId?: string | null;
  nomComplet: string;
  email: string;
  telephone?: string | null;
  role: UserRole;
  status: UserStatus;
  languePreferee: PreferredLanguage;
}
