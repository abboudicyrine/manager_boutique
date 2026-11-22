import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { AuthService } from './auth.service';
import { environment } from '../../../environments/environment';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;
  let routerSpy: { navigate: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    routerSpy = { navigate: vi.fn() };

    TestBed.configureTestingModule({
      providers: [
        AuthService,
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: Router, useValue: routerSpy }
      ]
    });

    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created and initial state unauthenticated', () => {
    expect(service).toBeTruthy();
    expect(service.isAuthenticated()).toBe(false);
    expect(service.accessToken()).toBeNull();
    expect(service.currentUser()).toBeNull();
  });

  it('should authenticate and store token in-memory on successful login', () => {
    const mockResponse = {
      accessToken: 'test-jwt-token-xyz',
      tokenType: 'Bearer',
      expiresIn: 3600,
      userId: '123e4567-e89b-12d3-a456-426614174000',
      email: 'admin@boutiquemanager.com',
      role: 'SUPER_ADMIN' as const,
      preferredLanguage: 'FR' as const
    };

    service.login({ email: 'admin@boutiquemanager.com', password: 'password123' }).subscribe((res) => {
      expect(res.accessToken).toBe('test-jwt-token-xyz');
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/auth/login`);
    expect(req.request.method).toBe('POST');
    req.flush(mockResponse);

    expect(service.isAuthenticated()).toBe(true);
    expect(service.accessToken()).toBe('test-jwt-token-xyz');
    expect(service.currentUser()?.role).toBe('SUPER_ADMIN');
    expect(service.isSuperAdmin()).toBe(true);
  });

  it('should clear in-memory token and navigate to /auth/login on logout', () => {
    // Set initial logged in state
    service.login({ email: 'admin@boutiquemanager.com', password: 'password' }).subscribe();
    const req = httpMock.expectOne(`${environment.apiUrl}/auth/login`);
    req.flush({
      accessToken: 'token-abc',
      tokenType: 'Bearer',
      expiresIn: 3600,
      userId: 'id-1',
      email: 'admin@test.com',
      role: 'SUPER_ADMIN',
      preferredLanguage: 'FR'
    });

    expect(service.isAuthenticated()).toBe(true);

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.accessToken()).toBeNull();
    expect(service.currentUser()).toBeNull();
    expect(routerSpy.navigate).toHaveBeenCalledWith(['/auth/login']);
  });
});
