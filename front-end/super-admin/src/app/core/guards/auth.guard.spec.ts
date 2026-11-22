import { TestBed } from '@angular/core/testing';
import { Router, UrlTree } from '@angular/router';
import { authGuard } from './auth.guard';
import { AuthService } from '../services/auth.service';
import { signal } from '@angular/core';
import { UserMeResponse } from '../models';

describe('authGuard', () => {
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

  it('should allow authenticated SUPER_ADMIN user', () => {
    authServiceMock.isAuthenticated.mockReturnValue(true);
    authServiceMock.currentUser.mockReturnValue({
      id: 'uuid-1',
      nomComplet: 'Super Admin',
      email: 'admin@test.com',
      role: 'SUPER_ADMIN',
      status: 'ACTIVE',
      languePreferee: 'FR'
    } as UserMeResponse);

    const result = TestBed.runInInjectionContext(() => authGuard({} as any, {} as any));

    expect(result).toBe(true);
  });

  it('should reject non SUPER_ADMIN roles to /auth/access-denied', () => {
    authServiceMock.isAuthenticated.mockReturnValue(true);
    authServiceMock.currentUser.mockReturnValue({
      id: 'uuid-2',
      nomComplet: 'Boutique Owner',
      email: 'boutique@test.com',
      role: 'ADMIN_BOUTIQUE',
      status: 'ACTIVE',
      languePreferee: 'FR'
    } as UserMeResponse);

    const result = TestBed.runInInjectionContext(() => authGuard({} as any, {} as any));

    expect(routerMock.createUrlTree).toHaveBeenCalledWith(['/auth/access-denied']);
    expect(result).toEqual({ path: '/auth/access-denied' });
  });
});
