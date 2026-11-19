import { Component, signal, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { CardModule } from 'primeng/card';
import { Arrondissement } from '../../../../../core/models/landing.models';
import { listArrondissement } from '../../../../../shared/utils/listArrondissements';
import { ContactInfoCardComponent, ContactDetails } from './contact-info-card.component';

@Component({
    selector: 'app-direction-search',
    standalone: true,
    imports: [CommonModule, FormsModule, TranslateModule, SelectModule, TableModule, CardModule, ContactInfoCardComponent],
    template: `
        <div class="flex flex-col gap-12">
            <!-- Search Control -->
            <div class="glass-card p-8 lg:p-12 border-t-8 border-onas-primary shadow-2xl relative overflow-hidden group">
                <div class="absolute top-0 end-0 w-64 h-64 bg-onas-primary/5 rounded-full blur-3xl -me-32 -mt-32"></div>

                <div class="relative z-10 flex flex-col md:flex-row items-center gap-8 lg:gap-12">
                    <div class="shrink-0 w-16 h-16 rounded-2xl bg-onas-primary text-white flex items-center justify-center shadow-lg group-hover:rotate-6 transition-transform">
                        <i class="pi pi-search text-2xl"></i>
                    </div>

                    <div class="flex-1 w-full">
                        <label class="block text-[10px] font-black text-onas-primary mb-4 uppercase tracking-[0.2em] whitespace-nowrap">
                            {{ 'contact.search.title' | translate }}
                        </label>
                        <p-select
                            [options]="uniqueDirections()"
                            [(ngModel)]="selectedDirectionName"
                            (onChange)="onDirectionChange()"
                            optionLabel="label"
                            optionValue="value"
                            [filter]="true"
                            [placeholder]="'contact.search.placeholder' | translate"
                            styleClass="w-full onas-premium-select !py-3"
                            panelStyleClass="onas-premium-select-panel"
                            appendTo="body"
                        >
                        </p-select>
                    </div>
                </div>
            </div>

            <div class="grid grid-cols-1 xl:grid-cols-12 gap-12 items-start">
                <!-- Selected Direction Details -->
                @if (selectedDirectionDetails(); as details) {
                    <div class="xl:col-span-5 animate-in fade-in slide-in-from-start duration-700">
                        <app-contact-info-card [title]="currentLang() === 'fr' ? details.Direction : details.DirectionAr" [details]="getContactDetails(details)"> </app-contact-info-card>
                    </div>
                } @else {
                    <div class="xl:col-span-12 hidden xl:flex justify-center">
                        <div class="w-full max-w-2xl min-h-[400px] border-2 border-dashed border-onas-border-card/50 rounded-[2.5rem] items-center justify-center p-12 text-center group flex">
                            <div class="max-w-xs">
                                <i class="pi pi-info-circle text-4xl text-onas-text-muted/30 mb-6 group-hover:scale-110 transition-transform"></i>
                                <p class="text-onas-text-muted font-bold">
                                    {{ 'contact.search.placeholder' | translate }}
                                </p>
                            </div>
                        </div>
                    </div>
                }

                <!-- Arrondissements Table -->
                <div class="xl:col-span-7">
                    @if (filteredArrondissements().length > 0) {
                        <div class="glass-card !rounded-[2.5rem] overflow-hidden shadow-2xl border-none ring-1 ring-onas-border-card/50 animate-in fade-in slide-in-from-bottom-4 duration-700 h-full">
                            <div class="bg-onas-primary/5 p-8 border-b border-onas-border-card/50 flex items-center justify-between">
                                <h4 class="text-xl font-black text-onas-primary flex items-center gap-3">
                                    <span class="w-8 h-8 rounded-lg bg-onas-primary text-white text-sm flex items-center justify-center">
                                        {{ filteredArrondissements().length }}
                                    </span>
                                    {{ 'contact.search.arrondissement_title' | translate }}
                                </h4>
                            </div>
                            <div class="p-4">
                                <p-table [value]="filteredArrondissements()" [responsiveLayout]="'stack'" styleClass="p-datatable-sm !border-none custom-onas-table">
                                    <ng-template pTemplate="header">
                                        <tr class="!bg-transparent">
                                            <th class="!bg-onas-bg-soft !text-onas-text-muted !font-black !uppercase !text-[10px] !tracking-widest !py-6">{{ 'contacter_col_arrondissement' | translate }}</th>
                                            <th class="!bg-onas-bg-soft !text-onas-text-muted !font-black !uppercase !text-[10px] !tracking-widest !py-6">{{ 'contacter_col_adresse' | translate }}</th>
                                            <th class="!bg-onas-bg-soft !text-onas-text-muted !font-black !uppercase !text-[10px] !tracking-widest !py-6">{{ 'contacter_col_tel' | translate }}</th>
                                        </tr>
                                    </ng-template>
                                    <ng-template pTemplate="body" let-item>
                                        <tr class="hover:bg-onas-primary/5 transition-all duration-300 group">
                                            <td class="!py-6 !font-black !text-onas-text-title">
                                                {{ currentLang() === 'fr' ? item.Arrondissement : item.ArrondissementAr }}
                                            </td>
                                            <td class="!py-6 !text-onas-text-body !font-medium">
                                                <div class="flex items-start gap-2">
                                                    <i class="pi pi-map-marker text-onas-primary/50 group-hover:text-onas-primary mt-1 shrink-0"></i>
                                                    <span>{{ currentLang() === 'fr' ? item.Adresse : item.AdresseAr }}</span>
                                                </div>
                                            </td>
                                            <td class="!py-6 !whitespace-nowrap !font-black !text-onas-primary !text-sm" dir="ltr">
                                                <div class="flex items-center gap-2">
                                                    <i class="pi pi-phone text-onas-primary/50 group-hover:text-onas-primary shrink-0"></i>
                                                    <span>{{ item.telephone }}</span>
                                                </div>
                                            </td>
                                        </tr>
                                    </ng-template>
                                </p-table>
                            </div>
                        </div>
                    } @else if (selectedDirectionName()) {
                        <div class="glass-card !rounded-[2.5rem] p-12 text-center shadow-xl border-none ring-1 ring-onas-border-card/50">
                            <i class="pi pi-building text-4xl text-onas-text-muted/20 mb-6"></i>
                            <p class="text-onas-text-muted font-bold">{{ 'contact_no_arrondissement' | translate }}</p>
                        </div>
                    }
                </div>
            </div>
        </div>
    `
})
export class DirectionSearchComponent {
    private translate = inject(TranslateService);

    selectedDirectionName = signal<string | null>(null);
    currentLang = signal<string>(this.translate.currentLang || 'fr');

    constructor() {
        this.translate.onLangChange.subscribe((event) => {
            this.currentLang.set(event.lang);
        });
    }

    uniqueDirections = computed(() => {
        const directions = (listArrondissement as Arrondissement[]).filter((d) => d.Arrondissement === 'Direction');
        return directions
            .map((d) => ({
                label: (this.currentLang() === 'fr' ? d.Direction : d.DirectionAr) || d.Direction,
                value: d.Direction
            }))
            .sort((a, b) => a.label.localeCompare(b.label));
    });

    selectedDirectionDetails = computed(() => {
        const name = this.selectedDirectionName();
        if (!name) return null;
        return (listArrondissement as Arrondissement[]).find((d) => d.Direction === name && d.Arrondissement === 'Direction') || null;
    });

    filteredArrondissements = computed(() => {
        const name = this.selectedDirectionName();
        if (!name) return [];
        return (listArrondissement as Arrondissement[]).filter((d) => d.Direction === name && d.Arrondissement !== 'Direction');
    });

    onDirectionChange() {
        // Scroll to details if needed
    }

    getContactDetails(entry: Arrondissement): ContactDetails {
        return {
            address: (this.currentLang() === 'fr' ? entry.Adresse : entry.AdresseAr) || entry.Adresse,
            phone: entry.telephone,
            fax: entry.fax,
            email: entry.mail
        };
    }
}
