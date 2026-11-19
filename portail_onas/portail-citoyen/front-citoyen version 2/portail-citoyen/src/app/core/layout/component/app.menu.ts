import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { NAVIGATION_CONFIG } from '../../navigation/navigation.config';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AppMenuitem } from './app.menuitem';
import { AuthStore } from '../../auth/auth.store';

@Component({
    selector: 'app-menu',
    standalone: true,
    imports: [CommonModule, AppMenuitem, TranslateModule],
    template: `
        <ul class="layout-menu">
            <ng-container *ngFor="let item of model; let i = index">
                <li app-menuitem *ngIf="!item.separator" [item]="item" [root]="true"></li>
                <li *ngIf="item.separator" class="menu-separator"></li>
            </ng-container>
            
            <li class="menu-separator my-4 border-t border-slate-100 dark:border-zinc-800"></li>
            
           <!--  <li app-menuitem [item]="logoutItem" [root]="true" class="logout-menu-item"></li> -->
        </ul>
    `
})
export class AppMenu {
    private readonly translate = inject(TranslateService);
    private readonly authStore = inject(AuthStore);

    model: any[] = [];

    logoutItem = {
        label: 'btn_deconecter',
        icon: 'pi pi-sign-out',
        class: 'text-red-500 font-bold',
        command: () => this.authStore.logout()
    };

    constructor() {
        this.updateMenu();

        this.translate.onLangChange.subscribe(() => {
            this.updateMenu();
            this.logoutItem = {
                ...this.logoutItem,
                label: this.translate.instant('btn_deconecter')
            };
        });
    }

    private updateMenu() {
        this.model = NAVIGATION_CONFIG.map(item => this.mapMenuItem(item));
    }

    private mapMenuItem(item: any): any {
        return {
            label: this.translate.instant(item.label),
            icon: item.icon,
            routerLink: item.routerLink,
            items: item.items ? item.items.map((child: any) => this.mapMenuItem(child)) : undefined,
            separator: item.separator,
            command: item.command
        };
    }
}
