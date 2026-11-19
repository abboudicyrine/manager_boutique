import { Component, OnInit, signal, computed, effect, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { CarouselModule } from 'primeng/carousel';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TooltipModule } from 'primeng/tooltip';
import { listArrondissement } from '../../../../shared/utils/listArrondissements';
import { SharedAnimations } from '../../../../shared/animations/shared-animations';
import { Arrondissement } from '../../../../core/models/landing.models';
import { LayoutService } from '../../../../core/services/layout.service';

@Component({
    selector: 'app-services-carousel',
    standalone: true,
    imports: [CommonModule, FormsModule, TranslateModule, CarouselModule, ButtonModule, InputTextModule, IconFieldModule, InputIconModule, TooltipModule],
    animations: [SharedAnimations],
    templateUrl: './services-carousel.component.html',
    styleUrl: './services-carousel.component.scss'
})
export class ServicesCarouselComponent implements OnInit {
    private layoutService = inject(LayoutService);
    searchTerm = signal('');
    isRtl = this.layoutService.isRTL;

    private items = signal<Arrondissement[]>(listArrondissement);

    filteredItems = computed(() => {
        const term = this.searchTerm().trim().toLowerCase();
        if (!term) return this.items();

        const normalize = (str: string | undefined | null) => {
            if (!str) return '';
            return str
                .toLowerCase()
                .trim()
                .normalize('NFD')
                .replace(/[\u0300-\u036f]/g, ''); // Remove accents
        };

        const normalizedTerm = normalize(term);

        return this.items().filter((item) => {
            const searchFields = [item.Direction, item.Arrondissement, item.Adresse, item.telephone, item.mail, item.DirectionAr, item.ArrondissementAr, item.AdresseAr];

            return searchFields.some((field) => normalize(field).includes(normalizedTerm));
        });
    });

    clearSearch() {
        this.searchTerm.set('');
    }

    responsiveOptions = [
        {
            breakpoint: '1400px',
            numVisible: 4,
            numScroll: 1
        },
        {
            breakpoint: '1200px',
            numVisible: 3,
            numScroll: 1
        },
        {
            breakpoint: '992px',
            numVisible: 2,
            numScroll: 1
        },
        {
            breakpoint: '576px',
            numVisible: 1,
            numScroll: 1
        }
    ];

    constructor() {}

    ngOnInit() {}
}
