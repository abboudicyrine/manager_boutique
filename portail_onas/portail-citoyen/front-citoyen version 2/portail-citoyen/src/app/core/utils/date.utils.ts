/**
 * Date utility functions for ONAS UI
 * Provides timezone-safe date-only formatting and parsing for API requests and PrimeNG DatePicker
 */

/**
 * Formats a JavaScript Date to 'YYYY-MM-DD' string using local calendar dates (timezone-safe).
 * Avoids the UTC-shift problem caused by Date.toISOString().
 *
 * @param date - The Date object to format
 * @returns 'YYYY-MM-DD' string or undefined if date is null/undefined/invalid
 */
export function formatDateForApi(date: Date | null | undefined): string | undefined {
  if (!date || isNaN(date.getTime())) {
    return undefined;
  }
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

/**
 * Safely parses an API date string ('YYYY-MM-DD') into a local Date object.
 *
 * @param dateStr - The date string to parse
 * @returns Date object or null if invalid
 */
export function parseApiDate(dateStr: string | null | undefined): Date | null {
  if (!dateStr || typeof dateStr !== 'string') {
    return null;
  }
  const parts = dateStr.trim().split('-');
  if (parts.length === 3) {
    const year = parseInt(parts[0], 10);
    const month = parseInt(parts[1], 10) - 1;
    const day = parseInt(parts[2], 10);
    const date = new Date(year, month, day);
    if (!isNaN(date.getTime())) {
      return date;
    }
  }
  const parsed = new Date(dateStr);
  return isNaN(parsed.getTime()) ? null : parsed;
}
