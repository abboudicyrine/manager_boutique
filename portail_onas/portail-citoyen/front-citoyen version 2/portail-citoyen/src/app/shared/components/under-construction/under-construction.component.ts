import { Component, input, inject } from '@angular/core';
import { CommonModule, Location } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';

@Component({
    selector: 'app-under-construction',
    standalone: true,
    imports: [CommonModule, RouterModule, TranslateModule, ButtonModule],
    templateUrl: './under-construction.component.html',
    styleUrls: ['./under-construction.component.scss']
})
export class UnderConstructionComponent {
    private readonly router = inject(Router);
    private readonly location = inject(Location);

    titleKey = input<string>('common.under_construction.title');
    messageKey = input<string>('common.under_construction.message');
    secondaryMessageKey = input<string>('common.under_construction.secondary_message');
    backRoute = input<string>('/dashboard');
    backLabelKey = input<string>('common.under_construction.back_dashboard');

    get isRTL(): boolean {
        return document.documentElement.dir === 'rtl';
    }

    goBack(): void {
        if (window.history.length > 2) {
            this.location.back();
        } else {
            this.router.navigate([this.backRoute()]);
        }
    }
}
