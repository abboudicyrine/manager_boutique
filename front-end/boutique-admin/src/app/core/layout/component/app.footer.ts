import { Component } from '@angular/core';

@Component({
    selector: 'app-footer',
    standalone: true,
    template: `
        <div class="layout-footer flex items-center justify-between text-xs text-slate-500 py-3 border-t border-slate-200 dark:border-zinc-800">
            <span>&copy; {{ currentYear }} Boutique Manager</span>
            <span>Mobile-First &bull; Devise TND (3 décimales)</span>
        </div>
    `
})
export class AppFooter {
    currentYear = new Date().getFullYear();
}
