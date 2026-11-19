import { Component, input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
    selector: 'app-empty-state',
    standalone: true,
    imports: [CommonModule],
    template: `
        <div class="flex flex-col items-center justify-center p-12 text-center bg-onas-bg-soft/50 rounded-2xl border-2 border-dashed border-onas-border-card animate-fadein">
            <div class="w-20 h-20 bg-onas-bg-card shadow-sm rounded-full flex items-center justify-center mb-6">
                <i [class]="icon() + ' text-slate-300 dark:text-zinc-700 text-4xl'"></i>
            </div>
            <h3 class="text-lg font-bold text-onas-text-title mb-2">{{ title() }}</h3>
            <p class="text-sm text-onas-text-muted max-w-[300px] font-medium leading-relaxed italic">
                {{ description() }}
            </p>
            <div class="mt-6">
                <ng-content></ng-content>
            </div>
        </div>
    `
})
export class EmptyStateComponent {
    title = input.required<string>();
    description = input.required<string>();
    icon = input<string>('pi pi-inbox');
}
