import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LoginComponent } from './login.component';
import { AuthService } from '../../core/services/auth.service';
import { LanguageService } from '../../core/services/language.service';
import { Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { provideTranslateService } from '@ngx-translate/core';
import { signal } from '@angular/core';

describe('LoginComponent (Boutique Admin)', () => {
  let component: LoginComponent;
  let fixture: ComponentFixture<LoginComponent>;
  let authServiceMock: {
    login: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };
  let routerMock: {
    navigate: ReturnType<typeof vi.fn>;
  };
  let languageServiceMock: {
    currentLang: ReturnType<typeof signal<string>>;
    setLanguage: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    authServiceMock = {
      login: vi.fn(),
      logout: vi.fn()
    };
    routerMock = {
      navigate: vi.fn()
    };
    languageServiceMock = {
      currentLang: signal('fr'),
      setLanguage: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideTranslateService(),
        { provide: AuthService, useValue: authServiceMock },
        { provide: Router, useValue: routerMock },
        { provide: LanguageService, useValue: languageServiceMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create and form should be initially invalid', () => {
    expect(component).toBeTruthy();
    expect(component.loginForm.valid).toBe(false);
  });

  it('should validate email format and required fields', () => {
    const emailCtrl = component.loginForm.get('email');
    const passCtrl = component.loginForm.get('password');

    emailCtrl?.setValue('');
    passCtrl?.setValue('');
    expect(emailCtrl?.hasError('required')).toBe(true);
    expect(passCtrl?.hasError('required')).toBe(true);

    emailCtrl?.setValue('invalid-email');
    expect(emailCtrl?.hasError('email')).toBe(true);

    emailCtrl?.setValue('commercant@boutique.tn');
    passCtrl?.setValue('Password123!');
    expect(component.loginForm.valid).toBe(true);
  });

  it('should handle successful login flow and navigate to /dashboard for ADMIN_BOUTIQUE', () => {
    component.loginForm.setValue({
      email: 'commercant@boutique.tn',
      password: 'Password123!'
    });

    authServiceMock.login.mockReturnValue(of({
      accessToken: 'token-xyz',
      tokenType: 'Bearer',
      expiresIn: 3600,
      userId: 'id-1',
      tenantId: 'tenant-1',
      email: 'commercant@boutique.tn',
      role: 'ADMIN_BOUTIQUE',
      preferredLanguage: 'FR'
    }));

    component.onSubmit();

    expect(authServiceMock.login).toHaveBeenCalledWith({
      email: 'commercant@boutique.tn',
      password: 'Password123!'
    });
    expect(component.loading()).toBe(false);
    expect(routerMock.navigate).toHaveBeenCalledWith(['/dashboard']);
  });

  it('should display error message on failed login (401)', () => {
    component.loginForm.setValue({
      email: 'commercant@boutique.tn',
      password: 'WrongPassword'
    });

    authServiceMock.login.mockReturnValue(throwError(() => ({ status: 401 })));

    component.onSubmit();

    expect(component.loading()).toBe(false);
    expect(component.errorMessage()).toBeTruthy();
    expect(routerMock.navigate).not.toHaveBeenCalled();
  });

  it('should reject non ADMIN_BOUTIQUE user login (e.g. SUPER_ADMIN)', () => {
    component.loginForm.setValue({
      email: 'superadmin@boutiquemanager.com',
      password: 'Password123!'
    });

    authServiceMock.login.mockReturnValue(of({
      accessToken: 'token-superadmin',
      tokenType: 'Bearer',
      expiresIn: 3600,
      userId: 'id-sa',
      tenantId: null,
      email: 'superadmin@boutiquemanager.com',
      role: 'SUPER_ADMIN',
      preferredLanguage: 'FR'
    }));

    component.onSubmit();

    expect(authServiceMock.logout).toHaveBeenCalled();
    expect(component.errorMessage()).toBeTruthy();
    expect(routerMock.navigate).not.toHaveBeenCalledWith(['/dashboard']);
  });

  it('should display network error message on status 0', () => {
    component.loginForm.setValue({
      email: 'commercant@boutique.tn',
      password: 'Password123!'
    });

    authServiceMock.login.mockReturnValue(throwError(() => ({ status: 0 })));

    component.onSubmit();

    expect(component.loading()).toBe(false);
    expect(component.errorMessage()).toBeTruthy();
    expect(routerMock.navigate).not.toHaveBeenCalled();
  });

  it('should display error message on account suspended (403)', () => {
    component.loginForm.setValue({
      email: 'commercant@boutique.tn',
      password: 'Password123!'
    });

    authServiceMock.login.mockReturnValue(throwError(() => ({
      status: 403,
      error: { message: 'Ce compte est suspendu.' }
    })));

    component.onSubmit();

    expect(component.loading()).toBe(false);
    expect(component.errorMessage()).toBe('Ce compte est suspendu.');
    expect(routerMock.navigate).not.toHaveBeenCalled();
  });

  it('should switch language via LanguageService', () => {
    component.switchLanguage('ar');
    expect(languageServiceMock.setLanguage).toHaveBeenCalledWith('ar');
  });
});
