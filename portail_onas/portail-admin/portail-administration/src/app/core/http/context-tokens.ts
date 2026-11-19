import { HttpContextToken } from '@angular/common/http';

export const SKIP_AUTH = new HttpContextToken<boolean>(() => false);
export const SKIP_LOADER = new HttpContextToken<boolean>(() => false);
export const NO_TOAST = new HttpContextToken<boolean>(() => false);
export const NO_REDIRECT = new HttpContextToken<boolean>(() => false);
export const SKIP_RETRY = new HttpContextToken<boolean>(() => false);
export const CORRELATION_ID = new HttpContextToken<string | null>(() => null);
export const TIMEOUT_MS = new HttpContextToken<number>(() => 15000);
