import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';

@Component({
  selector: 'app-onas-sonede-widget',
  standalone: true,
  imports: [CommonModule, TranslateModule, ButtonModule, TooltipModule],
  template: `
    <div class="relative group overflow-hidden bg-white dark:bg-zinc-900 rounded-[2rem] border border-onas-border-card shadow-sm onas-dashboard-widget">
      <!-- Premium Background Accent -->
      <div class="absolute inset-0 bg-gradient-to-r from-onas-primary/5 to-transparent opacity-50 group-hover:opacity-100 transition-opacity duration-500"></div>
      
      <!-- Decorative Elements -->
      <div class="absolute -top-12 -right-12 w-32 h-32 bg-onas-primary/5 rounded-full blur-3xl group-hover:bg-onas-primary/10 transition-all duration-700"></div>

      <div class="relative p-5 md:p-6 flex flex-col md:flex-row items-center gap-6 z-10">
        <!-- SONEDE Official Identity Section -->
        <div class="flex-shrink-0 w-[52px] h-[52px] md:w-[64px] md:h-[64px] bg-white rounded-2xl shadow-sm border border-slate-100 flex items-center justify-center p-2 group-hover:scale-105 transition-all duration-300">
           <img 
              src="assets/images/SONEDE_logo.png" 
              alt="SONEDE" 
              class="w-full h-full object-contain"
           />
        </div>

        <!-- Text Content -->
        <div class="flex-grow text-center md:text-start">
          <div class="flex flex-col items-center md:items-start mb-1">
            <span class="inline-flex items-center px-2.5 py-1 rounded-lg text-[7px] font-black uppercase tracking-[0.2em] bg-onas-ui-hover dark:bg-zinc-800 text-onas-ui-text-accent border border-onas-border-card mb-2">
               {{ 'sonede.partner-label' | translate }}
            </span>
            <h3 class="text-xl font-black text-onas-text-title dark:text-zinc-100 tracking-tight m-0 uppercase leading-none">
               {{ 'sonede.title' | translate }}
            </h3>
          </div>
          <p class="text-[11px] md:text-xs text-onas-text-muted dark:text-zinc-400 font-medium leading-relaxed max-w-2xl truncate hidden md:block">
            {{ 'sonede.description' | translate }}
          </p>
        </div>

        <!-- Action Section -->
        <div class="flex-shrink-0 w-full md:w-auto">
          <a 
            href="https://portail.sonede.com.tn/" 
            target="_blank" 
            class="no-underline block group/btn"
            [pTooltip]="'sonede.tooltip' | translate"
            tooltipPosition="top">
            <button class="w-full md:w-auto flex items-center justify-center gap-3 bg-onas-primary hover:bg-[#1a7fac] text-white font-black uppercase text-[10px] tracking-[0.2em] px-10 py-4 rounded-2xl transition-all active:scale-95 shadow-lg shadow-onas-primary/20 group-hover/btn:shadow-xl group-hover/btn:shadow-onas-primary/30 overflow-hidden relative">
                <!-- Shine Effect -->
                <div class="absolute inset-0 w-1/2 h-full bg-white/20 -skew-x-[30deg] -translate-x-full group-hover/btn:animate-[shine_1s_ease-in-out]"></div>
                
                <span class="relative z-10">{{ 'sonede.cta' | translate }}</span>
                <i class="pi pi-external-link relative z-10 text-[10px] transition-transform group-hover/btn:translate-x-1 group-hover/btn:-translate-y-0.5 rtl:rotate-180"></i>
            </button>
          </a>
        </div>
      </div>
    </div>
  `,
  styles: [`
    @keyframes shine {
      0% { transform: translateX(-150%) skewX(-30deg); }
      100% { transform: translateX(250%) skewX(-30deg); }
    }
    :host {
        display: block;
        width: 100%;
    }
    :host ::ng-deep .p-tooltip {
       font-size: 10px;
       font-weight: 900;
       text-transform: uppercase;
       letter-spacing: 0.1em;
    }
  `]
})
export class OnasSonedeWidget {}
