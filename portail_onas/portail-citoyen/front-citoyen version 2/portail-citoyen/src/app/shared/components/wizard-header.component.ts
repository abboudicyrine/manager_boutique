import { Component, input, output } from '@angular/core';
import { CommonModule, DecimalPipe } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';

export interface WizardStep {
  label: string;
  subtitle?: string;
}

@Component({
  selector: 'app-wizard-header',
  standalone: true,
  imports: [CommonModule, TranslateModule],
  providers: [DecimalPipe],
  template: `
    <div class="flex flex-col gap-6">
      
      <!-- Title & Step Info Row -->
      <div class="flex flex-col md:flex-row justify-between items-start md:items-center gap-4 border-b border-onas-border-card/50 pb-4">
        <div class="flex flex-col gap-1" [style.text-align]="isRTL ? 'right' : 'left'">
          <span class="text-[10px] font-black text-[#09549e] dark:text-[#226a7b] uppercase tracking-widest">
            {{ 'branchement.step_indicator' | translate: { current: currentStep() + 1, total: steps().length } }}
          </span>
          <h3 class="text-lg font-black text-onas-text-title tracking-tight">
            {{ steps()[currentStep()].label | translate }}
          </h3>
          @if (steps()[currentStep()].subtitle) {
            <p class="text-xs text-onas-text-muted mt-0.5">
              {{ steps()[currentStep()].subtitle | translate }}
            </p>
          }
        </div>
        <div class="flex items-center gap-2 bg-[#09549e]/10 text-[#09549e] px-3.5 py-1.5 rounded-full text-xs font-black self-stretch md:self-auto justify-center">
          <i class="pi pi-chart-bar"></i>
          <span>{{ progressPercentage() | number:'1.0-0' }}%</span>
        </div>
      </div>

      <!-- Progress Bar -->
      <div class="relative w-full h-2 bg-onas-bg-soft dark:bg-zinc-800 rounded-full overflow-hidden">
        <div 
          class="absolute top-0 h-full bg-gradient-to-r from-[#09549e] to-[#226a7b] transition-all duration-500 ease-out"
          [style.width.%]="progressPercentage()"
          [style.right]="isRTL ? '0' : 'auto'"
          [style.left]="isRTL ? 'auto' : '0'">
        </div>
      </div>

      <!-- Step Circles and Labels -->
      <div class="flex flex-col md:flex-row justify-between items-stretch gap-6 md:gap-2">
        @for (step of steps(); track $index) {
          <div class="flex items-center w-full md:w-auto">
            <!-- Step Circle and Label -->
            <div 
              class="flex items-center gap-3 cursor-pointer select-none"
              (click)="onStepClick($index)">
              <div 
                class="w-10 h-10 rounded-full flex items-center justify-center border-2 transition-all font-bold text-sm"
                [ngClass]="{
                  'bg-[#09549e] border-[#09549e] text-white shadow-md shadow-blue-500/20': currentStep() === $index,
                  'bg-[#09549e]/10 border-[#09549e]/30 text-[#09549e] dark:text-[#226a7b]': currentStep() > $index,
                  'bg-onas-bg-soft border-onas-border-card text-onas-text-muted': currentStep() < $index
                }">
                @if (currentStep() > $index) {
                  <i class="pi pi-check text-xs"></i>
                } @else {
                  {{ $index + 1 }}
                }
              </div>
              <div class="flex flex-col">
                <span 
                  class="text-xs font-black uppercase tracking-wider transition-colors"
                  [ngClass]="{
                    'text-onas-text-title': currentStep() === $index,
                    'text-onas-text-muted': currentStep() !== $index
                  }">
                  {{ step.label | translate }}
                </span>
              </div>
            </div>

            <!-- Connecting Line between steps (hidden on mobile, visible on desktop except last item) -->
            @if ($index < steps().length - 1) {
              <div 
                class="hidden md:block flex-grow h-0.5 min-w-[30px] lg:min-w-[70px] mx-4 bg-onas-border-card transition-all"
                [ngClass]="{'bg-[#09549e]/45': currentStep() > $index}">
              </div>
            }
          </div>
        }
      </div>
    </div>
  `
})
export class WizardHeaderComponent {
  steps = input.required<WizardStep[]>();
  currentStep = input.required<number>();
  progressPercentage = input.required<number>();
  stepValidity = input.required<boolean[]>();
  
  stepClick = output<number>();

  get isRTL(): boolean {
    return document.documentElement.dir === 'rtl';
  }

  onStepClick(index: number) {
    let isReachable = true;
    for (let i = 0; i < index; i++) {
      if (!this.stepValidity()[i]) {
        isReachable = false;
        break;
      }
    }
    if (isReachable) {
      this.stepClick.emit(index);
    }
  }
}
