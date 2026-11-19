import { Component, inject, OnInit } from '@angular/core';
import { OnasStatsWidget } from './components/onas-stats-widget';
import { OnasPoliceWidget } from './components/onas-police-widget';
import { OnasSonedeWidget } from './components/onas-sonede-widget';
import { OnasReclamationWidget } from './components/onas-reclamation-widget';
import { DashboardStore } from '../../core/store/dashboard.store';
import { DashboardRefreshService } from '../../core/services/dashboard-refresh.service';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { MessageModule } from 'primeng/message';
import { ProgressBarModule } from 'primeng/progressbar';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
    selector: 'app-dashboard',
    standalone: true,
    imports: [
        CommonModule,
        TranslateModule,
        OnasStatsWidget,
        OnasPoliceWidget,
        OnasSonedeWidget,
        OnasReclamationWidget,
        MessageModule,
        ProgressBarModule,
        PageHeaderComponent
    ],
    template: `
        <div class="dashboard-page-shell">
            <div class="relative z-10 flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
                
                <app-page-header 
                    [title]="'menu.dashboard' | translate" 
                    [subtitle]="'dashboard.subtitle' | translate" />

                <!-- Global Loading & Error Handling -->
                @if (refreshService.loading()) {
                    <p-progressBar mode="indeterminate" [style]="{'height': '4px', 'position': 'fixed', 'top': '0', 'left': '0', 'width': '100%', 'z-index': '9999'}" />
                }

                @if (store.error()) {
                    <div class="mb-6">
                        <p-message severity="error" [text]="'dashboard.error' | translate" styleClass="w-full shadow-lg" />
                    </div>
                }

                <!-- Stats Row -->
                <app-onas-stats-widget class="animate-onas-fade-in-slide-up animate-delay-100 block" />

                <!-- Content Grid -->
                <div class="grid grid-cols-12 gap-8 items-start">
                    <!-- Left Column: Reclamation Form -->
                    <div class="col-span-12 lg:col-span-12 xl:col-span-6 xl:sticky xl:top-24 animate-onas-fade-in-slide-up animate-delay-200">
                        <app-onas-reclamation-widget />
                    </div>

                    <!-- Right Column: Police/Contracts Table -->
                    <div class="col-span-12 lg:col-span-12 xl:col-span-6 animate-onas-fade-in-slide-up animate-delay-300">
                        <app-onas-police-widget />
                    </div>

                    <!-- Bottom Row: SONEDE Partner Bridge (Full Width) -->
                    <div class="col-span-12 animate-onas-fade-in-slide-up animate-delay-400">
                        <app-onas-sonede-widget />
                    </div>
                </div>
            </div>
        </div>
    `
})
export class Dashboard implements OnInit {
    protected store = inject(DashboardStore);
    protected refreshService = inject(DashboardRefreshService);

    ngOnInit() {
        this.refreshService.triggerRefresh();
    }
}
