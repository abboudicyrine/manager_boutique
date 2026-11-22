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
