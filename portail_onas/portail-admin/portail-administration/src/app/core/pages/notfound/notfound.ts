import { Component, inject } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { RippleModule } from 'primeng/ripple';
import { AppFloatingConfigurator } from '../../layout/component/app.floatingconfigurator';
import { TranslateModule } from '@ngx-translate/core';

@Component({
    selector: 'app-notfound',
    standalone: true,
  imports: [
    RouterModule,
    ButtonModule,
    RippleModule,
    AppFloatingConfigurator,
    TranslateModule
  ],
  styles: [
    `
      .auth-container {
        display: flex;
        align-items: center;
        justify-content: center;
        min-height: 100vh;
        width: 100%;
        position: relative;
        overflow: hidden;
      }

      .glass-card {
        position: relative;
        z-index: 10;
        background: rgba(255, 255, 255, 0.75);
        border: 1px solid rgba(255, 255, 255, 0.4);
        box-shadow: 0 50px 100px -20px rgba(0, 0, 0, 0.15), 0 30px 60px -30px rgba(0, 0, 0, 0.2);
        backdrop-filter: blur(25px);
        animation: fade-slide-up 0.8s cubic-bezier(0.2, 0.8, 0.2, 1) forwards;
        max-width: 720px;
        width: 90%;
        border-radius: 3rem;
        padding: 4.5rem 2rem;
        display: flex;
        flex-direction: column;
        align-items: center;
        text-align: center;

        .app-dark & {
          background: rgba(15, 23, 42, 0.7);
          border: 1px solid rgba(255, 255, 255, 0.1);
          box-shadow: 0 50px 100px -20px rgba(0, 0, 0, 0.5);
        }
      }

      .onas-logo-404 {
        width: 200px;
        height: auto;
        margin-bottom: 3.5rem;
        
        @media (max-width: 991px) {
          width: 220px;
        }
        @media (max-width: 576px) {
          width: 180px;
          margin-bottom: 2.5rem;
        }
      }

      .warning-icon {
        color: var(--primary-color);
        font-size: 3.5rem;
        margin-bottom: 1rem;
        opacity: 0.9;
      }

      .error-code {
        font-size: 10rem;
        font-weight: 900;
        line-height: 1;
        letter-spacing: -5px;
        background: linear-gradient(135deg, #09549e 0%, #226a7b 100%);
        -webkit-background-clip: text;
        -webkit-text-fill-color: transparent;
        margin-bottom: 2rem;
        filter: drop-shadow(0 15px 30px rgba(9, 84, 158, 0.2));

        @media (max-width: 991px) {
          font-size: 8rem;
          letter-spacing: -3px;
        }
        @media (max-width: 576px) {
          font-size: 6rem;
          letter-spacing: -2px;
          margin-bottom: 1.5rem;
        }
      }

      :host-context([dir="rtl"]) .error-code {
        letter-spacing: 0;
      }

      .text-strong {
        font-size: 2.5rem;
        font-weight: 800;
        color: #0f172a;
        margin-bottom: 1rem;
        letter-spacing: -1px;

        .app-dark & {
          color: #f8fafc;
        }
        
        @media (max-width: 576px) {
          font-size: 2rem;
        }
      }

      .text-muted {
        font-size: 1.15rem;
        color: #475569;
        max-width: 540px;
        line-height: 1.6;
        margin-bottom: 3.5rem;

        .app-dark & {
          color: #94a3b8;
        }

        @media (max-width: 576px) {
          font-size: 1rem;
          margin-bottom: 2.5rem;
        }
      }

      @keyframes fade-slide-up {
        from {
          opacity: 0;
          transform: translateY(60px);
        }
        to {
          opacity: 1;
          transform: translateY(0);
        }
      }

      .notfound-actions {
        display: flex;
        flex-direction: row;
        justify-content: center;
        align-items: center;
        gap: 16px;
        margin-top: 32px;
        width: 100%;

        @media (max-width: 640px) {
          flex-direction: column;
        }

        ::ng-deep {
          .p-button {
            min-height: 52px;
            min-width: 240px;
            border-radius: 12px !important;
            font-weight: 700;
            font-size: 1rem;
            transition: all 0.3s cubic-bezier(0.4, 0, 0.2, 1);
            display: flex;
            justify-content: center;
            align-items: center;
            border-width: 2px;

            @media (max-width: 640px) {
              width: 100% !important;
              min-width: 100% !important;
            }

            &:hover {
              transform: translateY(-4px);
            }

            .p-button-label {
               flex: none;
            }
          }

          .btn-primary-onas {
           // background: linear-gradient(135deg, #09549e 0%, #226a7b 100%) !important;
            border: none !important;
            color: #ffffff !important;
            box-shadow: 0 12px 24px -6px rgba(9, 84, 158, 0.4) !important;

            &:hover {
              box-shadow: 0 20px 32px -8px rgba(9, 84, 158, 0.5) !important;
            }
          }

          .btn-secondary-onas {
            border-color: #64748b !important;
            color: #64748b !important;
            background: transparent !important;

            .app-dark & {
              border-color: #1e292c !important;
              color: #1a1c1d !important;
            }
          }
        }
      }
    `
  ],
  template: `
    <app-floating-configurator />

    <div class="auth-container">
        <div class="auth-background-layer"></div>

        <div class="glass-card">
            <!-- 1. ONAS Logo -->
            <img src="assets/images/onas-logo.png" alt="ONAS Logo" class="onas-logo-404" />

            <!-- 2. Warning Icon -->
            <i class="pi pi-exclamation-triangle warning-icon"></i>

            <!-- 3. Large 404 -->
            <div class="error-code">404</div>

            <!-- 4. Page Title -->
            <h1 class="text-strong">
                {{ 'error.notFound.title' | translate }}
            </h1>

            <!-- 5. Description -->
            <p class="text-muted">
                {{ 'error.notFound.description' | translate }}
            </p>

            <!-- 6. Action Buttons -->
            <div class="notfound-actions">
                <p-button
                    [label]="'error.notFound.backDashboard' | translate"
                    icon="pi pi-home"
                    (click)="goHome()"
                    styleClass="btn-primary-onas"
                ></p-button>

                <p-button
                    [label]="'error.notFound.backHome' | translate"
                    icon="pi pi-sign-in"
                    (click)="goLogin()"
                    styleClass="btn-secondary-onas"
                ></p-button>
            </div>
        </div>
    </div>
  `
})
export class NotFound {
  private readonly router = inject(Router);

  goHome() {
    this.router.navigate(['/dashboard']);
  }

  goLogin() {
    this.router.navigate(['/auth/login']);
  }
}