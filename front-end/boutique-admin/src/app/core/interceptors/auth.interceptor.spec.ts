import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from '../services/auth.service';
import { LanguageService } from '../services/language.service';
import { signal } from '@angular/core';

describe('authInterceptor (Boutique Admin)', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;
  let authServiceMock: {
    accessToken: ReturnType<typeof signal<string | null>>;
    logout: ReturnType<typeof vi.fn>;
  };
  let routerMock: {
    navigate: ReturnType<typeof vi.fn>;
  };
  let languageServiceMock: {
    currentLang: ReturnType<typeof signal<string>>;
  };

  beforeEach(() => {
    authServiceMock = {
      accessToken: signal<string | null>(null),
      logout: vi.fn()
    };
    routerMock = {
      navigate: vi.fn()
    };
    languageServiceMock = {
      currentLang: signal('fr')
    };

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: authServiceMock },
        { provide: Router, useValue: routerMock },
        { provide: LanguageService, useValue: languageServiceMock }
      ]
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should not add Authorization header if token is null', () => {
    httpClient.get('/api/suppliers').subscribe();

    const req = httpMock.expectOne('/api/suppliers');
    expect(req.request.headers.has('Authorization')).toBe(false);
    expect(req.request.headers.get('Accept-Language')).toBe('fr');
    req.flush([]);
  });

  it('should add Authorization Bearer header if token is present', () => {
    authServiceMock.accessToken.set('valid-btq-token');

    httpClient.get('/api/suppliers').subscribe();

    const req = httpMock.expectOne('/api/suppliers');
    expect(req.request.headers.get('Authorization')).toBe('Bearer valid-btq-token');
    expect(req.request.headers.get('Accept-Language')).toBe('fr');
    req.flush([]);
  });

  it('should propagate Arabic Accept-Language header when currentLang is ar', () => {
    languageServiceMock.currentLang.set('ar');
    httpClient.get('/api/invoices').subscribe();

    const req = httpMock.expectOne('/api/invoices');
    expect(req.request.headers.get('Accept-Language')).toBe('ar');
    req.flush([]);
  });

  it('should not add Authorization header to /api/auth/login even if token is present', () => {
    authServiceMock.accessToken.set('some-token');

    httpClient.post('/api/auth/login', {}).subscribe();

    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });

  it('should call authService.logout on 401 Unauthorized', () => {
    authServiceMock.accessToken.set('expired-token');

    httpClient.get('/api/suppliers').subscribe({
      error: () => {}
    });

    const req = httpMock.expectOne('/api/suppliers');
    req.flush({ message: 'Unauthorized' }, { status: 401, statusText: 'Unauthorized' });

    expect(authServiceMock.logout).toHaveBeenCalled();
  });

  it('should navigate to /auth/access-denied on 403 Forbidden', () => {
    authServiceMock.accessToken.set('valid-token');

    httpClient.get('/api/forbidden-resource').subscribe({
      error: () => {}
    });

    const req = httpMock.expectOne('/api/forbidden-resource');
    req.flush({ message: 'Forbidden' }, { status: 403, statusText: 'Forbidden' });

    expect(routerMock.navigate).toHaveBeenCalledWith(['/auth/access-denied']);
  });
});
