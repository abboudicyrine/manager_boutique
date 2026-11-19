import { Component, inject, signal, AfterViewInit, OnDestroy, PLATFORM_ID } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { RouterModule, Router, NavigationStart, NavigationEnd, NavigationCancel, NavigationError } from '@angular/router';
import { HeaderComponent } from './header.component';
import { FooterComponent } from './footer.component';
import { FloatingActionsComponent } from '../../shared/components/floating-actions/floating-actions.component';
import { LayoutService } from '../services/layout.service';
import { ProgressBarModule } from 'primeng/progressbar';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs/operators';

@Component({
    selector: 'app-main-layout',
    standalone: true,
    imports: [CommonModule, RouterModule, HeaderComponent, FooterComponent, FloatingActionsComponent, ProgressBarModule],
    template: `
        <div class="layout-wrapper" [ngClass]="{ 'layout-rtl': isRTL(), 'image-preview-open': isImagePreviewOpen() }">
            <p-progressBar *ngIf="isLoading()" mode="indeterminate" [style]="{ height: '3px', position: 'fixed', top: '0', left: '0', width: '100%', 'z-index': '9999' }"> </p-progressBar>

            <div class="app-shell-background-layer"></div>

            <!-- Header visibility managed via CSS to prevent layout shift and scroll jump -->
            <app-header></app-header>

            <main class="layout-main">
                <router-outlet></router-outlet>
            </main>

            <app-footer></app-footer>

            <!-- Global Floating Actions -->
            <app-floating-actions></app-floating-actions>
        </div>
    `,
    styles: [
        `
            .layout-wrapper {
                display: flex;
                flex-direction: column;
                min-height: 100vh;
                position: relative;
            }
            .layout-main {
                flex: 1;
                z-index: 1;
            }
            :host ::ng-deep .layout-rtl {
                direction: rtl;
            }
            /* Extra safety to ensure scroll lock and focus */
            .image-preview-open {
                overflow: hidden !important;
                height: 100vh !important;
            }
        `
    ]
})
export class MainLayoutComponent implements AfterViewInit, OnDestroy {
    layoutService = inject(LayoutService);
    router = inject(Router);
    platformId = inject(PLATFORM_ID);

    isRTL = this.layoutService.isRTL;
    isImagePreviewOpen = signal(false);
    private lastScrollY = 0;

    private observer: MutationObserver | null = null;

    isLoading = toSignal(
        this.router.events.pipe(
            filter((event) => event instanceof NavigationStart || event instanceof NavigationEnd || event instanceof NavigationCancel || event instanceof NavigationError),
            map((event) => event instanceof NavigationStart)
        ),
        { initialValue: false }
    );

    ngAfterViewInit() {
        if (isPlatformBrowser(this.platformId)) {
            // PrimeNG appends the image mask to the body
            this.observer = new MutationObserver(() => {
                const hasMask = !!document.querySelector('.p-image-mask');
                if (this.isImagePreviewOpen() !== hasMask) {
                    if (hasMask) {
                        // Opening: Save current scroll position
                        this.lastScrollY = window.scrollY;
                        document.body.classList.add('image-preview-open');
                    } else {
                        // Closing: Prepare to restore scroll
                        document.body.classList.remove('image-preview-open');

                        // Restore scroll position after DOM updates
                        setTimeout(() => {
                            window.scrollTo({
                                top: this.lastScrollY,
                                behavior: 'auto'
                            });
                        }, 0);
                    }
                    this.isImagePreviewOpen.set(hasMask);
                }
            });

            this.observer.observe(document.body, {
                childList: true,
                subtree: true // More robust detection
            });
        }
    }

    ngOnDestroy() {
        if (this.observer) {
            this.observer.disconnect();
        }
    }
}
