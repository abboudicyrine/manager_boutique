import { Component } from '@angular/core';

@Component({
    selector: 'app-footer',
    standalone: true,
    template: `
        <div class="layout-footer flex items-center justify-between text-xs text-slate-500 py-3 border-t border-slate-200 dark:border-zinc-800">
            <span>&copy; {{ currentYear }} Boutique Manager &bull; Super Admin</span>
            <span>Platform Supervision</span>
        </div>
    `
})
export class AppFooter {
    currentYear = new Date().getFullYear();
}
