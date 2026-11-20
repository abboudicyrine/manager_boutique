import { Component, input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
    selector: 'app-page-header',
    standalone: true,
    imports: [CommonModule],
    template: `
        <div class="mb-6 flex flex-col md:flex-row md:items-center md:justify-between gap-4">
            <div>
                <h1 class="text-2xl font-bold tracking-tight text-slate-800 dark:text-white">{{ title() }}</h1>
                @if (subtitle()) {
                    <p class="text-sm text-slate-500 dark:text-slate-400 mt-1">{{ subtitle() }}</p>
                }
            </div>
            <div>
                <ng-content select="[actions]"></ng-content>
            </div>
        </div>
    `
})
export class PageHeaderComponent {
    title = input.required<string>();
    subtitle = input<string>('');
}
