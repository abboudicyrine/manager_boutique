/**
 * Centralized Storage Keys for the ONAS Portal.
 * Use these constants to avoid magic strings across the application.
 */
export const STORAGE_KEYS = {
    LANGUAGE: 'onas.lang',
    TOKEN: 'onas.token',
    USER: 'onas.user',
    THEME: 'onas.theme',
    LOGIN_HEADER: 'onas.login_header',
    DB_EMPLOYEES: 'employees_db' // For Fake Backend
} as const;
