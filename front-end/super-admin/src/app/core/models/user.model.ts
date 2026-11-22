/**
 * User account role.
 * Exactly two roles in Boutique Manager V1:
 * - SUPER_ADMIN: platform administrator.
 * - ADMIN_BOUTIQUE: boutique tenant account and data owner (owner_user_id).
 */
export type UserRole = 'SUPER_ADMIN' | 'ADMIN_BOUTIQUE';

/**
 * User account status.
 */
export type UserStatus = 'ACTIVE' | 'SUSPENDED';

/**
 * Preferred user interface language.
 */
export type PreferredLanguage = 'FR' | 'AR';

/**
 * User account DTO returned by Super Admin APIs.
 * Note: Never exposes internal JPA entities or password hashes.
 */
export interface UserAccountDto {
  id: string; // UUID
  nomComplet: string;
  email: string;
  telephone?: string | null;
  role: UserRole;
  status: UserStatus;
  languePreferee: PreferredLanguage;
  createdByUserId?: string | null;
  createdAt: string; // ISO-8601 UTC
  updatedAt: string; // ISO-8601 UTC
  activeSubscription?: {
    dateDebut: string;
    dateFinExclusive: string;
    dureeMois: number;
    isActive: boolean;
  } | null;
}

/**
 * Request payload for creating a new ADMIN_BOUTIQUE account by the Super Admin.
 */
export interface CreateAdminBoutiqueRequest {
  nomComplet: string;
  email: string;
  telephone?: string;
  password: string;
  languePreferee?: PreferredLanguage;
  initialSubscriptionMonths?: number;
  subscriptionNote?: string;
}

/**
 * Request payload for updating account status (e.g. suspend or activate).
 */
export interface UpdateUserStatusRequest {
  status: UserStatus;
  reason?: string;
}

/**
 * Request payload for updating account profile information.
 */
export interface UpdateUserProfileRequest {
  nomComplet: string;
  telephone?: string;
  languePreferee?: PreferredLanguage;
}
