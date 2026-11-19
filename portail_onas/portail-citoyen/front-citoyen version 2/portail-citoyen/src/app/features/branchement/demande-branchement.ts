import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { trigger, transition, style, animate } from '@angular/animations';
import { TranslateModule } from '@ngx-translate/core';
import { Router } from '@angular/router';
import { MessageService } from 'primeng/api';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { WizardHeaderComponent, WizardStep } from '../../shared/components/wizard-header.component';
import { WizardFooterComponent } from '../../shared/components/wizard-footer.component';
import { StepInformationsComponent } from './components/step-informations';
import { StepPiecesJointesComponent } from './components/step-pieces-jointes';
import { StepConfirmationComponent } from './components/step-confirmation';
import { BranchementStore } from './store/branchement.store';

const stepAnimation = trigger('stepAnimation', [
  transition(':enter', [
    style({ opacity: 0, transform: 'translateY(8px)' }),
    animate('250ms ease-out', style({ opacity: 1, transform: 'translateY(0)' }))
  ])
]);

@Component({
  selector: 'app-demande-branchement',
  standalone: true,
  animations: [stepAnimation],
  imports: [
    CommonModule,
    TranslateModule,
    PageHeaderComponent,
    WizardHeaderComponent,
    WizardFooterComponent,
    StepInformationsComponent,
    StepPiecesJointesComponent,
    StepConfirmationComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1200px] mx-auto min-h-screen">
      <app-page-header 
        [title]="'branchement.title' | translate" 
        [subtitle]="'branchement.subtitle' | translate" />

      <!-- Step Indicator (Progress Bar) via Reusable Wizard Header -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-6">
        <app-wizard-header
          [steps]="steps"
          [currentStep]="store.currentStep()"
          [progressPercentage]="store.progressPercentage()"
          [stepValidity]="store.stepValidity()"
          (stepClick)="onStepSelect($event)" />
      </div>

      <!-- Premium Card Content Container -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden flex flex-col p-8 md:p-12 min-h-[420px] transition-all hover:shadow-lg">
        
        <div class="flex-grow">
          @switch (store.currentStep()) {
            @case (0) {
              <div [@stepAnimation] class="w-full">
                <app-step-informations />
              </div>
            }
            @case (1) {
              <div [@stepAnimation] class="w-full">
                <app-step-pieces-jointes />
              </div>
            }
            @case (2) {
              <div [@stepAnimation] class="w-full">
                <app-step-confirmation />
              </div>
            }
          }
        </div>

        <!-- Reusable Wizard Footer -->
        <app-wizard-footer
          [canGoNext]="store.canGoNext() && !store.apiLoading() && !store.isSubmitting()"
          [canGoPrevious]="store.canGoPrevious() && !store.isSubmitting()"
          [isLastStep]="store.currentStep() === store.totalSteps() - 1"
          [isValid]="store.isFormValid() && !store.isSubmitting()"
          [lastStepLabel]="'branchement.recap.validate_btn'"
          [lastStepSeverity]="'success'"
          (next)="onNext()"
          (previous)="onPrevious()"
          (cancel)="onCancel()" />
      </div>
    </div>
  `
})
export class DemandeBranchementComponent implements OnInit {
  protected store = inject(BranchementStore);
  private router = inject(Router);
  private messageService = inject(MessageService);



  ngOnInit() {
    if (!this.store.isResuming()) {
      this.store.resetWorkflow();
    }
    this.store.clearResumingFlag();
  }

  protected steps: WizardStep[] = [
    { label: 'branchement.step.informations', subtitle: 'branchement.confirm.recap' },
    { label: 'branchement.step.pieces_jointes', subtitle: 'branchement.pieces.title' },
    { label: 'branchement.step.recapitulatif', subtitle: 'branchement.recap.subtitle' }
  ];

  onStepSelect(index: number) {
    const currentStep = this.store.currentStep();
    const validity = this.store.stepValidity();

    if (index === 0) {
      this.store.goToStep(0);
    } else if (index === 1 && validity[0]) {
      this.store.goToStep(1);
    } else if (index === 2 && validity[0] && validity[1]) {
      this.store.goToStep(2);
    }
  }

  onNext() {
    const currentStep = this.store.currentStep();
    const isCurrentValid = this.store.currentStepValid();

    if (!isCurrentValid && currentStep < this.store.totalSteps() - 1) {
      this.store.triggerValidation();

      setTimeout(() => {
        this.scrollToFirstInvalid();
      }, 50);
      return;
    }

    if (currentStep === 0) {
      this.store.saveDraft(
        () => {
          this.messageService.add({
            severity: 'success',
            summary: 'Succès',
            detail: 'Demande enregistrée avec succès'
          });
          this.store.goNext();
        },
        (errorMsg) => {
          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: errorMsg
          });
        }
      );
    } else if (currentStep === 1) {
      this.store.goNext();
    } else if (currentStep === 2) {
      if (this.store.isFormValid()) {
        this.store.validateDemande(
          true,
          () => {
            this.messageService.add({
              severity: 'success',
              summary: 'Succès',
              detail: 'Demande de branchement soumise avec succès'
            });
            this.store.resetWorkflow();
            setTimeout(() => {
              this.router.navigate(['/dashboard']);
            }, 1500);
          },
          (errorMsg) => {
            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail: errorMsg
            });
          }
        );
      }
    }
  }

  onPrevious() {
    this.store.goPrevious();
  }

  onCancel() {
    this.store.reset();
    this.router.navigate(['/dashboard']);
  }

  private scrollToFirstInvalid() {
    const selectors = [
      'input.ng-invalid',
      'select.ng-invalid',
      'textarea.ng-invalid',
      '.ng-invalid input',
      '.ng-invalid select',
      '.ng-invalid textarea',
      '[formControlName].ng-invalid',
      '.p-inputwrapper-focus',
      '.ng-invalid .p-component'
    ];
    
    let firstInvalidEl: HTMLElement | null = null;
    for (const selector of selectors) {
      firstInvalidEl = document.querySelector(selector);
      if (firstInvalidEl) {
        break;
      }
    }
    
    if (!firstInvalidEl) {
      firstInvalidEl = document.querySelector('.ng-invalid');
    }
    
    if (firstInvalidEl) {
      firstInvalidEl.scrollIntoView({ behavior: 'smooth', block: 'center' });
      
      const inputEl = firstInvalidEl.tagName === 'INPUT' || firstInvalidEl.tagName === 'TEXTAREA' || firstInvalidEl.tagName === 'SELECT'
        ? firstInvalidEl 
        : firstInvalidEl.querySelector('input, select, textarea') as HTMLElement;
      
      if (inputEl) {
        inputEl.focus();
      } else {
        firstInvalidEl.focus();
      }
    }
  }
}
