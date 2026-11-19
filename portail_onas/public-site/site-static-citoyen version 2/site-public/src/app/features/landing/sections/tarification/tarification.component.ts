import { Component, signal, computed, effect, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { SelectModule } from 'primeng/select';
import { CardModule } from 'primeng/card';
import { ImageModule } from 'primeng/image';
import { SharedAnimations } from '../../../../shared/animations/shared-animations';
import { listTarif } from '../../../../shared/utils/listTarif';
import { TarifUsage } from '../../../../core/models/landing.models';
import { LayoutService } from '../../../../core/services/layout.service';

@Component({
    selector: 'app-tarification',
    standalone: true,
    imports: [CommonModule, FormsModule, TranslateModule, SelectModule, CardModule, ImageModule],
    animations: [SharedAnimations],
    templateUrl: './tarification.component.html',
    styles: [
        `
            :host ::ng-deep {
                .premium-select {
                    border-radius: 1.25rem;
                    border: 1px solid var(--onas-border-card);
                    background: var(--onas-bg-soft);
                    padding: 0.5rem;
                    transition: all 0.3s ease;

                    &:hover {
                        border-color: var(--onas-primary);
                    }

                    &.p-focus {
                        border-color: var(--onas-primary);
                        box-shadow: 0 0 0 4px rgba(36, 149, 205, 0.1);
                    }

                    .p-select-label {
                        font-weight: 700;
                        color: var(--onas-text-title);
                        padding-inline-start: 1rem;
                    }
                }
            }
        `
    ]
})
export class TarificationComponent {
    private layoutService = inject(LayoutService);
    isRtl = this.layoutService.isRTL;
    selectedUsageLabel = signal<string>('');

    private usages = signal<TarifUsage[]>(listTarif);

    currentUsage = computed(() => {
        return this.usages().find((u) => u.lib_usage_fr === this.selectedUsageLabel()) || null;
    });

    tarifOptions = computed(() => {
        return this.usages().map((u) => ({
            label: this.isRtl() ? u.lib_usage_ar : u.lib_usage_fr,
            value: u.lib_usage_fr
        }));
    });

    usageDetailImg = computed(() => {
        const usage = this.currentUsage();
        if (!usage) return '';
        const file = this.isRtl() ? usage.fichier_ar : usage.fichier_fr;
        return `./assets/images/tarifs/${file}`;
    });

    globalStructureImg = computed(() => {
        const lang = this.isRtl() ? 'ar' : 'fr';
        return `./assets/images/tarifs/tarification_${lang}.png`;
    });

    constructor() {
        // Initialize from first item
        if (listTarif.length > 0) {
            this.selectedUsageLabel.set(listTarif[0].lib_usage_fr);
        }
    }
}
