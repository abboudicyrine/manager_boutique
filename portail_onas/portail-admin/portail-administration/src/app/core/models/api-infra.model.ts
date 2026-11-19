export interface ApiResponse<T> {
    data: T;
    message?: string;
    success: boolean;
    errors?: string[];
    timestamp: string;
}

export interface PaginatedResponse<T> extends ApiResponse<T[]> {
    totalElements: number;
    totalPages: number;
    size: number;
    number: number;
}

export interface ApiError {
    code: string;
    message: string;
    details?: any;
}

export type RequestState<T> = {
    data: T | null;
    loading: boolean;
    error: string | null;
};

export interface ApiMessageResponse<T = unknown> {
  success?: boolean;
  code?: string;
  message?: string;
  messageFr?: string;
  messageAr?: string;
  data?: T;
}

export interface ApiBusinessError {
  code?: string;
  message?: string;
  messageFr?: string;
  messageAr?: string;
}
