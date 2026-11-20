import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { AppMenuitem } from './app.menuitem';
import { NAVIGATION_CONFIG, NavigationItem } from '../../navigation/navigation.config';

@Component({
    selector: 'app-menu',
    standalone: true,
    imports: [CommonModule, AppMenuitem, TranslateModule],
    template: `
        <ul class="layout-menu">
            @for (item of model; track item.label) {
                @if (!item.separator) {
                    <li app-menuitem [item]="item" [root]="true"></li>
                } @else {
                    <li class="menu-separator"></li>
                }
            }
        </ul>
    `
})
export class AppMenu {
    private readonly translate = inject(TranslateService);

    model: any[] = [];

    constructor() {
        this.updateMenu();
        this.translate.onLangChange.subscribe(() => {
            this.updateMenu();
        });
    }

    private updateMenu() {
        this.model = NAVIGATION_CONFIG.map((item) => this.mapMenuItem(item));
    }

    private mapMenuItem(item: NavigationItem): any {
        return {
            label: this.translate.instant(item.label),
            icon: item.icon,
            routerLink: item.routerLink,
            items: item.items ? item.items.map((child) => this.mapMenuItem(child)) : undefined,
            separator: item.separator
        };
    }
}
