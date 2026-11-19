import { Component, input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { BreadcrumbModule } from 'primeng/breadcrumb';
import { MenuItem } from 'primeng/api';

@Component({
    selector: 'app-page-header',
    standalone: true,
    imports: [CommonModule, RouterModule, BreadcrumbModule],
    template: `
        <div class="mb-6 flex flex-col gap-2">
            <div class="flex items-center justify-between">
                <div class="text-start">
                    <h1 class="text-2xl font-black text-onas-text-title tracking-tight">{{ title() }}</h1>
                    @if (subtitle()) {
                        <p class="text-sm text-onas-text-body font-medium italic">{{ subtitle() }}</p>
                    }
                </div>
                <div class="flex items-center gap-3">
                    <ng-content select="[actions]"></ng-content>
                </div>
            </div>
            @if (items().length > 0) {
                <p-breadcrumb [model]="items()" [home]="home" styleClass="bg-transparent border-0 p-0 text-xs"></p-breadcrumb>
            }
        </div>
    `
})
export class PageHeaderComponent {
    title = input.required<string>();
    subtitle = input<string>();
    items = input<MenuItem[]>([]);
    
    home: MenuItem = { icon: 'pi pi-home', routerLink: '/dashboard' };
}
