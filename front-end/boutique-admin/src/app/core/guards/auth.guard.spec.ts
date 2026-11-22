import { TestBed } from '@angular/core/testing';
import { Router, UrlTree } from '@angular/router';
import { authGuard } from './auth.guard';
import { AuthService } from '../services/auth.service';
import { UserMeResponse } from '../models';

describe('authGuard (Boutique Admin)', () => {
  let authServiceMock: {
    isAuthenticated: ReturnType<typeof vi.fn>;
    currentUser: ReturnType<typeof vi.fn>;
  };
  let routerMock: {
    createUrlTree: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    authServiceMock = {
      isAuthenticated: vi.fn(),
      currentUser: vi.fn()
    };
    routerMock = {
      createUrlTree: vi.fn().mockImplementation((commands: string[]) => ({ path: commands.join('/') } as unknown as UrlTree))
    };

    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: authServiceMock },
        { provide: Router, useValue: routerMock }
      ]
    });
  });

  it('should redirect unauthenticated users to /auth/login', () => {
    authServiceMock.isAuthenticated.mockReturnValue(false);

    const result = TestBed.runInInjectionContext(() => authGuard({} as any, {} as any));

    expect(routerMock.createUrlTree).toHaveBeenCalledWith(['/auth/login']);
    expect(result).toEqual({ path: '/auth/login' });
  });

  it('should allow authenticated ADMIN_BOUTIQUE user', () => {
    authServiceMock.isAuthenticated.mockReturnValue(true);
    authServiceMock.currentUser.mockReturnValue({
      id: 'uuid-1',
      tenantId: 'tenant-1',
      nomComplet: 'Commercant Test',
      email: 'commercant@test.com',
      role: 'ADMIN_BOUTIQUE',
      status: 'ACTIVE',
      languePreferee: 'FR'
    } as UserMeResponse);

    const result = TestBed.runInInjectionContext(() => authGuard({} as any, {} as any));

    expect(result).toBe(true);
  });

  it('should reject non ADMIN_BOUTIQUE roles (e.g. SUPER_ADMIN) to /auth/access-denied', () => {
    authServiceMock.isAuthenticated.mockReturnValue(true);
    authServiceMock.currentUser.mockReturnValue({
      id: 'uuid-sa',
      nomComplet: 'Super Admin',
      email: 'admin@platform.com',
      role: 'SUPER_ADMIN',
      status: 'ACTIVE',
      languePreferee: 'FR'
    } as UserMeResponse);

    const result = TestBed.runInInjectionContext(() => authGuard({} as any, {} as any));

    expect(routerMock.createUrlTree).toHaveBeenCalledWith(['/auth/access-denied']);
    expect(result).toEqual({ path: '/auth/access-denied' });
  });
});
