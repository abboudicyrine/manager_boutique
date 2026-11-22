/**
 * Subscription period status.
 * Evaluated from effective dates and revocation state:
 * - ACTIVE: dateDebut <= currentDate < dateFinExclusive AND revokedAt IS NULL
 * - EXPIRED: currentDate >= dateFinExclusive
 * - REVOKED: revokedAt IS NOT NULL
 * - PENDING: currentDate < dateDebut
 */
export type SubscriptionStatus = 'ACTIVE' | 'EXPIRED' | 'REVOKED' | 'PENDING';

/**
 * Subscription DTO representing a historical or active subscription period.
 */
export interface SubscriptionDto {
  id: string; // UUID
  ownerUserId: string; // UUID of the ADMIN_BOUTIQUE
  ownerNomComplet?: string;
  ownerEmail?: string;
  dateDebut: string; // YYYY-MM-DD
  dateFinExclusive: string; // YYYY-MM-DD
  dureeMois: number;
  activatedByUserId: string; // UUID of SUPER_ADMIN
  revokedAt?: string | null; // ISO-8601 UTC
  note?: string | null;
  createdAt: string; // ISO-8601 UTC
  status: SubscriptionStatus;
}

/**
 * Request payload to manually activate a new subscription period for a boutique.
 */
export interface ActivateSubscriptionRequest {
  ownerUserId: string;
  dateDebut: string; // YYYY-MM-DD
  dureeMois: number;
  note?: string;
}

/**
 * Request payload to manually renew an existing subscription period.
 * Typically extends from the current dateFinExclusive if active, or from today if expired.
 */
export interface RenewSubscriptionRequest {
  dureeMois: number;
  note?: string;
}

/**
 * Request payload to manually revoke an active subscription period.
 */
export interface RevokeSubscriptionRequest {
  reason?: string;
}
