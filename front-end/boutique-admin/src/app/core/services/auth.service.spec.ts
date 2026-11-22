import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { Router } from '@angular/router';
import { AuthService } from './auth.service';
import { environment } from '../../../environments/environment';

describe('AuthService (Boutique Admin)', () => {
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
    expect(service.tenantId()).toBeNull();
  });

  it('should authenticate and store token in-memory on successful login for ADMIN_BOUTIQUE', () => {
    const mockResponse = {
      accessToken: 'test-jwt-token-boutique',
      tokenType: 'Bearer',
      expiresIn: 3600,
      userId: '123e4567-e89b-12d3-a456-426614174000',
      tenantId: '987e6543-e21b-12d3-a456-426614174999',
      email: 'commercant@boutiquemanager.com',
      role: 'ADMIN_BOUTIQUE' as const,
      preferredLanguage: 'FR' as const
    };

    service.login({ email: 'commercant@boutiquemanager.com', password: 'password123' }).subscribe((res) => {
      expect(res.accessToken).toBe('test-jwt-token-boutique');
      expect(res.tenantId).toBe('987e6543-e21b-12d3-a456-426614174999');
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/auth/login`);
    expect(req.request.method).toBe('POST');
    req.flush(mockResponse);

    expect(service.isAuthenticated()).toBe(true);
    expect(service.accessToken()).toBe('test-jwt-token-boutique');
    expect(service.currentUser()?.role).toBe('ADMIN_BOUTIQUE');
    expect(service.isAdminBoutique()).toBe(true);
    expect(service.tenantId()).toBe('987e6543-e21b-12d3-a456-426614174999');
  });

  it('should clear in-memory token and navigate to /auth/login on logout', () => {
    service.login({ email: 'commercant@test.com', password: 'password' }).subscribe();
    const req = httpMock.expectOne(`${environment.apiUrl}/auth/login`);
    req.flush({
      accessToken: 'token-btq',
      tokenType: 'Bearer',
      expiresIn: 3600,
      userId: 'id-1',
      tenantId: 'tenant-1',
      email: 'commercant@test.com',
      role: 'ADMIN_BOUTIQUE',
      preferredLanguage: 'FR'
    });

    expect(service.isAuthenticated()).toBe(true);

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.accessToken()).toBeNull();
    expect(service.currentUser()).toBeNull();
    expect(service.tenantId()).toBeNull();
    expect(routerSpy.navigate).toHaveBeenCalledWith(['/auth/login']);
  });

  it('should fetch current user from /api/auth/me and update user state', () => {
    const mockUser = {
      id: 'uuid-1',
      tenantId: 'tenant-uuid-1',
      nomComplet: 'Mon Épicerie',
      email: 'epicerie@test.tn',
      telephone: '+216 20 000 000',
      role: 'ADMIN_BOUTIQUE' as const,
      status: 'ACTIVE' as const,
      languePreferee: 'AR' as const
    };

    service.fetchCurrentUser().subscribe((user) => {
      expect(user.nomComplet).toBe('Mon Épicerie');
    });

    const req = httpMock.expectOne(`${environment.apiUrl}/auth/me`);
    expect(req.request.method).toBe('GET');
    req.flush(mockUser);

    expect(service.currentUser()?.nomComplet).toBe('Mon Épicerie');
    expect(service.currentUser()?.tenantId).toBe('tenant-uuid-1');
  });
});
