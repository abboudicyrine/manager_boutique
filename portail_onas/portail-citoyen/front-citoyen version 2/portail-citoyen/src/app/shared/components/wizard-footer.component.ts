import { Component, input, output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-wizard-footer',
  standalone: true,
  imports: [CommonModule, TranslateModule, ButtonModule],
  template: `
    <div class="flex flex-col gap-4 mt-12 pt-6 border-t border-onas-border-card">
      
      <!-- Validation warning helper message -->
      @if (!canGoNext() && !isLastStep()) {
        <div class="flex items-center gap-2 text-amber-600 dark:text-amber-400 text-xs font-semibold animate-fadein"
          [ngClass]="{
            'justify-start': isRTL,
            'justify-end': !isRTL
          }">
          <i class="pi pi-exclamation-triangle"></i>
          <span>{{ 'branchement.validation_helper' | translate }}</span>
        </div>
      }
      
      <div class="flex justify-between w-full items-center">
        <!-- Cancel/Previous Action -->
        <div class="flex gap-3">
          <p-button 
            [label]="'btn_precedent' | translate" 
            [icon]="isRTL ? 'pi pi-arrow-right' : 'pi pi-arrow-left'"
            [disabled]="!canGoPrevious()"
            (click)="previous.emit()"
            severity="secondary" 
            [text]="true"
            styleClass="rounded-xl px-6 font-black text-[10px] tracking-widest ">
          </p-button>
        </div>

        <!-- Next/Submit Action -->
        <p-button 
          [label]="isLastStep() ? (lastStepLabel() | translate) : ('btn_suivant' | translate)" 
          [icon]="isLastStep() ? 'pi pi-check' : (isRTL ? 'pi pi-arrow-left' : 'pi pi-arrow-right')"
          [iconPos]="isRTL ? 'left' : 'right'"
          (click)="next.emit()"
          [severity]="isLastStep() ? lastStepSeverity() : 'primary'"
          [styleClass]="'rounded-xl px-8 shadow-lg font-black text-[10px] tracking-[0.2em]  active:scale-95 transition-all ' + 
            (isLastStep() 
              ? (isValid() ? (lastStepSeverity() === 'success' ? 'shadow-emerald-500/20' : 'shadow-blue-500/20') : 'opacity-50 cursor-not-allowed') 
              : (canGoNext() ? 'shadow-blue-500/20' : 'opacity-50 cursor-not-allowed'))">
        </p-button>
      </div>
    </div>
  `
})
export class WizardFooterComponent {
  canGoNext = input.required<boolean>();
  canGoPrevious = input.required<boolean>();
  isLastStep = input.required<boolean>();
  isValid = input.required<boolean>();
  lastStepLabel = input<string>('btn_valider');


  lastStepSeverity = input<'success' | 'primary' | 'secondary' | 'info' | 'warn' | 'help' | 'danger' | 'contrast'>('primary');

  next = output<void>();
  previous = output<void>();
  cancel = output<void>();

  get isRTL(): boolean {
    return document.documentElement.dir === 'rtl';
  }
}
