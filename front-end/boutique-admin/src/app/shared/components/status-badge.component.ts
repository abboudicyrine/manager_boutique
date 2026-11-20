import { Component, input, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TagModule } from 'primeng/tag';

@Component({
    selector: 'app-status-badge',
    standalone: true,
    imports: [CommonModule, TagModule],
    template: `
        <p-tag
            [value]="value()"
            [severity]="severity()"
            [rounded]="true"
            [icon]="icon()"
            styleClass="px-3 py-1 font-semibold text-xs shadow-xs"
        >
        </p-tag>
    `
})
export class StatusBadgeComponent {
    value = input.required<string>();
    type = input<'success' | 'info' | 'warn' | 'error' | 'secondary'>('info');

    severity = computed(() => {
        const t = this.type();
        return t === 'error' ? 'danger' : t;
    });

    icon = computed(() => {
        switch (this.type()) {
            case 'success':
                return 'pi pi-check-circle';
            case 'error':
                return 'pi pi-times-circle';
            case 'warn':
                return 'pi pi-exclamation-triangle';
            default:
                return 'pi pi-info-circle';
        }
    });
}
