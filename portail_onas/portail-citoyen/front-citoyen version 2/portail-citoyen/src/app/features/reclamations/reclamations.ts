import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { OnasReclamationWidget } from './components/onas-reclamation-widget';
import { ReclamationHistory } from './components/reclamation-history';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';

@Component({
    selector: 'app-reclamations',
    standalone: true,
    imports: [
        CommonModule,
        TranslateModule,
        OnasReclamationWidget,
        ReclamationHistory,
        PageHeaderComponent,
        ToastModule
    ],
    template: `
        <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
            <app-page-header 
                [title]="'menu.reclamations' | translate" 
                [subtitle]="'reclamation.subtitle' | translate" />

            <div class="grid grid-cols-12 gap-8 items-start">
                <!-- Left Column: New Reclamation Form -->
                <div class="col-span-12 xl:col-span-5 2xl:col-span-4 sticky top-6">
                    <app-onas-reclamation-widget />
                </div>

                <!-- Right Column: History -->
                <div class="col-span-12 xl:col-span-7 2xl:col-span-8">
                    <app-reclamation-history />
                </div>
            </div>
        </div>
    `
})
export class Reclamations {}
