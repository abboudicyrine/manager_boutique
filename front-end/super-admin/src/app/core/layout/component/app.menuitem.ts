import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { RippleModule } from 'primeng/ripple';
import { LayoutService } from '../service/layout.service';

@Component({
    selector: '[app-menuitem]',
    standalone: true,
    imports: [CommonModule, RouterModule, RippleModule],
    template: `
        @if (root() && isVisible()) {
            <div class="layout-menuitem-root-text">{{ item().label }}</div>
        }
        @if (hasRouterLink() && !hasChildren() && isVisible()) {
            <a
                (click)="itemClick($event)"
                [routerLink]="item().routerLink"
                routerLinkActive="active-route"
                [routerLinkActiveOptions]="{ exact: false }"
                tabindex="0"
                pRipple
            >
                <i [ngClass]="item().icon" class="layout-menuitem-icon"></i>
                <span class="layout-menuitem-text">{{ item().label }}</span>
            </a>
        }
        @if ((!hasRouterLink() || hasChildren()) && isVisible()) {
            <a (click)="itemClick($event)" tabindex="0" pRipple>
                <i [ngClass]="item().icon" class="layout-menuitem-icon"></i>
                <span class="layout-menuitem-text">{{ item().label }}</span>
                @if (hasChildren()) {
                    <i class="pi pi-fw pi-angle-down layout-submenu-toggler"></i>
                }
            </a>
        }
        @if (hasChildren() && isVisible() && (root() || active())) {
            <ul [class.layout-root-submenulist]="root()">
                @for (child of item().items; track child.label) {
                    <li app-menuitem [item]="child" [root]="false"></li>
                }
            </ul>
        }
    `,
    host: {
        '[class.active-menuitem]': 'active()',
        '[class.layout-root-menuitem]': 'root()'
    }
})
export class AppMenuitem {
    layoutService = inject(LayoutService);
    router = inject(Router);

    item = input<any>(null);
    root = input<boolean>(false);

    active = signal<boolean>(false);

    hasRouterLink = computed(() => !!this.item()?.routerLink);
    hasChildren = computed(() => !!this.item()?.items && this.item().items.length > 0);
    isVisible = computed(() => this.item()?.visible !== false);

    itemClick(event: Event) {
        if (this.item()?.disabled) {
            event.preventDefault();
            return;
        }

        if (this.hasChildren()) {
            this.active.update((prev) => !prev);
        }

        if (this.layoutService.isSidebarActive() && !this.hasChildren()) {
            this.layoutService.layoutState.update((prev) => ({
                ...prev,
                mobileMenuActive: false,
                overlayMenuActive: false
            }));
        }
    }
}
