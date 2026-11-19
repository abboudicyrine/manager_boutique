import { Component, signal, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { AccordionModule } from 'primeng/accordion';
import { SharedAnimations } from '../../../../shared/animations/shared-animations';
import { listPrestation } from '../../../../shared/utils/listPrestations';
import { Prestation } from '../../../../core/models/landing.models';
import { LayoutService } from '../../../../core/services/layout.service';

@Component({
    selector: 'app-faq',
    standalone: true,
    imports: [CommonModule, TranslateModule, AccordionModule],
    animations: [SharedAnimations],
    templateUrl: './faq.component.html',
    styleUrl: './faq.component.scss'
})
export class FaqComponent {
    layoutService = inject(LayoutService);
    isRtl = this.layoutService.isRTL;
    prestations = signal<Prestation[]>(listPrestation);

    getVal(item: { val_fr: string; val_ar: string }): string {
        return this.isRtl() ? item.val_ar : item.val_fr;
    }

    getLib(prestation: Prestation): string {
        return this.isRtl() ? prestation.lib_ar : prestation.lib_fr;
    }
}
