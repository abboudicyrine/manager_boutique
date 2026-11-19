import { Injectable, computed, signal, inject } from '@angular/core';
import { DemandeBranchement, PieceJointeMeta } from '../models/branchement.models';
import { BranchementService } from '../services/branchement.service';
import { finalize, toArray } from 'rxjs/operators';
import { forkJoin, of, concat } from 'rxjs';

export type VerificationStatus = 'idle' | 'success' | 'not_found' | 'unavailable' | 'error';

export function isStep1Valid(data: Partial<DemandeBranchement>): boolean {
  const commonValid =
    !!data.prenom?.trim() &&
    !!data.nom?.trim() &&
    !!data.cin?.trim() &&
    !!data.telephone?.trim() &&
    !!data.email?.trim() &&
    !!data.codePostal?.trim() &&
    !!data.codeArrondissement?.trim() &&
    !!data.adresse?.trim() &&
    !!data.execution;

  if (!commonValid) {
    return false;
  }

  if (data.nature === 'LOTISSEMENT') {
    return (
      data.categorie === 'LOTISSEMENT' &&
      data.codeType === 'LOTISSEMENT_GEN' &&
      !!data.referenceLotissement?.trim() &&
      Number(data.nombreLots) > 0
    );
  }

  if (data.nature === 'SIMPLE_BRANCHEMENT') {
    const categoryValid = [
      'PARTICULIER_DOMESTIQUE',
      'INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES',
      'ADMINISTRATION_BONCOMMANDE'
    ].includes(data.categorie ?? '');

    if (!categoryValid) {
      return false;
    }

    if (data.categorie === 'PARTICULIER_DOMESTIQUE') {
      return !!data.optionSonede;
    }

    return true;
  }

  return false;
}

@Injectable({
  providedIn: 'root'
})
export class BranchementStore {
  private service = inject(BranchementService);



  // State
  private _currentStep = signal<number>(0);
  private _totalSteps = signal<number>(3);
  private _stepValidity = signal<boolean[]>([false, false, false]);
  private _validationTriggered = signal<number>(0);

  // Submit state
  private _isSubmitting = signal<boolean>(false);
  private _submitError = signal<string | null>(null);
  private _idBranchement = signal<string | null>(null);
  private _draftNumber = signal<string | null>(null);

  // API Fetch/Verification State
  private _apiLoading = signal<boolean>(false);
  private _apiError = signal<string | null>(null);
  private _apiSuccess = signal<string | null>(null);
  private _isLockedFields = signal<boolean>(false);
  private _verificationStatus = signal<VerificationStatus>('idle');
  private _isResuming = signal<boolean>(false);

  private _formData = signal<Partial<DemandeBranchement>>({
    nature: 'SIMPLE_BRANCHEMENT',
    optionSonede: 'EXISTANT',
    prenom: '',
    nom: '',
    cin: '',
    telephone: '',
    email: '',
    adresse: '',
    codePostal: '',
    referenceSonede: '',
    referenceOnas: '',
    referenceLotissement: '',
    nombreLots: undefined,
    codeArrondissement: '',
    proprietaire: '',
    categorie: 'PARTICULIER_DOMESTIQUE',
    execution: 'ONAS',
    codeType: '',
    piecesJointes: []
  });

  // Selectors
  readonly currentStep = this._currentStep.asReadonly();
  readonly totalSteps = this._totalSteps.asReadonly();
  readonly stepValidity = this._stepValidity.asReadonly();
  readonly validationTriggered = this._validationTriggered.asReadonly();

  readonly isSubmitting = this._isSubmitting.asReadonly();
  readonly submitError = this._submitError.asReadonly();
  readonly idBranchement = this._idBranchement.asReadonly();
  readonly draftNumber = this._draftNumber.asReadonly();

  readonly apiLoading = this._apiLoading.asReadonly();
  readonly apiError = this._apiError.asReadonly();
  readonly apiSuccess = this._apiSuccess.asReadonly();
  readonly isLockedFields = this._isLockedFields.asReadonly();
  readonly verificationStatus = this._verificationStatus.asReadonly();
  readonly isResuming = this._isResuming.asReadonly();

  clearResumingFlag() {
    this._isResuming.set(false);
  }

  readonly formData = this._formData.asReadonly();

  readonly progressPercentage = computed(() => {
    return (this._currentStep() / (this._totalSteps() - 1)) * 100;
  });

  readonly currentStepValid = computed(() => {
    const step = this._currentStep();
    return this._stepValidity()[step] ?? false;
  });

  readonly canGoNext = computed(() => {
    return this._currentStep() < this._totalSteps() - 1 && this.currentStepValid();
  });

  readonly canGoPrevious = computed(() => {
    return this._currentStep() > 0;
  });

  readonly isFormValid = computed(() => {
    const validity = this._stepValidity();
    return validity[0] && validity[1] && validity[2];
  });

  // Actions
  goNext() {
    if (this.canGoNext()) {
      this._currentStep.update(step => step + 1);
    }
  }

  goPrevious() {
    if (this.canGoPrevious()) {
      this._currentStep.update(step => step - 1);
    }
  }

  goToStep(index: number) {
    if (index >= 0 && index < this._totalSteps()) {
      this._currentStep.set(index);
    }
  }

  triggerValidation() {
    this._validationTriggered.update(n => n + 1);
  }

  updateStepValidity(stepIndex: number, isValid: boolean) {
    this._stepValidity.update(validity => {
      const copy = [...validity];
      copy[stepIndex] = isValid;
      return copy;
    });
  }

  updatePartialData(partialData: Partial<DemandeBranchement>) {
    this._formData.update(data => ({ ...data, ...partialData }));
  }

  updatePiecesJointes(pieces: PieceJointeMeta[]) {
    this._formData.update(data => ({ ...data, piecesJointes: pieces }));
  }

  setVerificationStatus(status: VerificationStatus) {
    this._verificationStatus.set(status);
  }

  private mapSonedeVerificationError(error: any): string {
    if (error && error.isBusinessError) {
      const msg = error.message;
      if (msg && (msg.includes('incorrecte') || msg.includes('format') || msg.includes('chiffres'))) {
        return 'branchement.validation.sonede_reference_format_invalid';
      }
      return 'branchement.validation.sonede_reference_invalid';
    }

    if (error) {
      const status = error.status;
      if (status === 400 || status === 404) {
        return 'branchement.validation.sonede_reference_invalid';
      }
      if (status === 0 || status === 500 || status === 502 || status === 503 || status === 504) {
        return 'branchement.validation.sonede_service_unavailable';
      }
    }

    return 'branchement.validation.sonede_verification_failed';
  }

  // API Checkers (SIC query logic)
  checkSonedeRef(reference: string) {
    if (!reference || reference.trim() === '') {
      this._apiError.set('branchement.validation.reference_required');
      this._verificationStatus.set('idle');
      return;
    }

    // Validate format locally (8 digits only)
    const cleaned = reference.trim();
    const isDigits = /^[0-9]+$/.test(cleaned);
    if (cleaned.length !== 8 || !isDigits) {
      this._apiError.set('branchement.validation.sonede_reference_format_invalid');
      this._verificationStatus.set('error');
      return;
    }

    this._apiLoading.set(true);
    this._apiError.set(null);
    this._apiSuccess.set(null);
    this._verificationStatus.set('idle');

    this.service.fetchSonede(reference)
      .pipe(
        finalize(() => this._apiLoading.set(false))
      )
      .subscribe({
        next: (data) => {
          if (reference !== this._formData().referenceSonede) {
            return;
          }
          this.updatePartialData(data);
          this._isLockedFields.set(true);
          this._verificationStatus.set('success');
          this._apiSuccess.set('branchement.validation.reference_valid');
        },
        error: (err: any) => {
          if (reference !== this._formData().referenceSonede) {
            return;
          }
          this._isLockedFields.set(false);

          const mappedErr = this.mapSonedeVerificationError(err);
          this._apiError.set(mappedErr);

          if (mappedErr === 'branchement.validation.sonede_reference_invalid' || mappedErr === 'branchement.validation.sonede_reference_format_invalid') {
            this._verificationStatus.set('error');
          } else {
            this._verificationStatus.set('unavailable');
          }
        }
      });
  }

  checkOnasRef(reference: string) {
    if (!reference || reference.trim() === '') {
      this._apiError.set('branchement.validation.reference_required');
      this._verificationStatus.set('idle');
      return;
    }

    this._apiLoading.set(true);
    this._apiError.set(null);
    this._apiSuccess.set(null);
    this._verificationStatus.set('idle');

    this.service.fetchOnas(reference)
      .pipe(
        finalize(() => this._apiLoading.set(false))
      )
      .subscribe({
        next: (data) => {
          this.updatePartialData(data);
          this._isLockedFields.set(true);
          this._verificationStatus.set('success');
          this._apiSuccess.set('branchement.validation.reference_valid');
        },
        error: (err: Error) => {
          this._isLockedFields.set(false);
          if (err.message === 'SA1') {
            this._verificationStatus.set('not_found');
            this._apiError.set('branchement.validation.reference_not_found');
          } else {
            this._verificationStatus.set('unavailable');
            this._apiError.set('branchement.validation.sic_unavailable');
          }
        }
      });
  }

  unlockFields() {
    this._isLockedFields.set(false);
  }

  clearApiMessages() {
    this._apiError.set(null);
    this._apiSuccess.set(null);
    this._verificationStatus.set('idle');
  }

  clearSonedeVerification() {
    this._apiLoading.set(false);
    this._apiError.set(null);
    this._apiSuccess.set(null);
    this._isLockedFields.set(false);
    this._verificationStatus.set('idle');
  }

  // Load request draft by ID
  fetchDraft(id: string, callback?: () => void) {
    this._apiLoading.set(true);
    this._apiError.set(null);

    this.service.getById(id)
      .pipe(
        finalize(() => this._apiLoading.set(false))
      )
      .subscribe({
        next: (res) => {
          this._idBranchement.set(res.id);
          this._draftNumber.set(res.draftNumber);
          this.updatePartialData(res);

          // Restore verification success and field lock for verified SONEDE references
          if (res.nature === 'SIMPLE_BRANCHEMENT' && res.optionSonede === 'EXISTANT' && res.referenceSonede) {
            this._verificationStatus.set('success');
            this._isLockedFields.set(true);
          } else {
            this._verificationStatus.set('idle');
            this._isLockedFields.set(false);
          }

          if (callback) {
            callback();
          }
        },
        error: (err) => {
          console.error('Error fetching draft:', err);
          this._apiError.set('error.msg-err-sys');
        }
      });
  }

  // Save Connection Request Draft (Step 1 -> Step 2 transition)
  saveDraft(callback?: () => void, errorCallback?: (errMsg: string) => void) {
    const data = this._formData();
    if (data.nature === 'SIMPLE_BRANCHEMENT' && data.optionSonede === 'EXISTANT') {
      if (this._verificationStatus() !== 'success') {
        console.warn('Cannot save draft: SONEDE verification has not succeeded.');
        return;
      }
    }

    this._isSubmitting.set(true);
    this._submitError.set(null);

    const payload = {
      id: this._idBranchement(),
      ...this._formData()
    };

    this.service.saveDraft(payload)
      .pipe(
        finalize(() => this._isSubmitting.set(false))
      )
      .subscribe({
        next: (res) => {
          console.log('Draft saved successfully:', res);
          this._idBranchement.set(res.id);
          this._draftNumber.set(res.draftNumber);
          this.updatePartialData(res);
          if (callback) {
            callback();
          }
        },
        error: (err) => {
          console.error('Error saving draft:', err);
          this._submitError.set('error.msg-err-sys');
          if (errorCallback) {
            errorCallback(err?.error?.message || 'Erreur système lors de l\'enregistrement.');
          }
        }
      });
  }

  resumeDraft(id: string, callback?: (step: number) => void) {
    this._isResuming.set(true);
    this._apiLoading.set(true);
    this._apiError.set(null);

    this.service.getById(id)
      .pipe(
        finalize(() => this._apiLoading.set(false))
      )
      .subscribe({
        next: (res) => {
          this._idBranchement.set(res.id);
          this._draftNumber.set(res.draftNumber);
          this.updatePartialData(res);

          // Restore verification success and field lock for verified SONEDE references
          if (res.nature === 'SIMPLE_BRANCHEMENT' && res.optionSonede === 'EXISTANT' && res.referenceSonede) {
            this._verificationStatus.set('success');
            this._isLockedFields.set(true);
          } else {
            this._verificationStatus.set('idle');
            this._isLockedFields.set(false);
          }

          // Always resume from Step 1 (Informations, index 0) to allow edits/corrections
          this.goToStep(0);

          if (callback) {
            callback(0);
          }
        },
        error: (err) => {
          console.error('Error resuming draft:', err);
          this._apiError.set('error.msg-err-sys');
        }
      });
  }

  // Upload document physically
  uploadFile(docCode: string, file: File, callback?: () => void) {
    const id = this._idBranchement();
    if (!id) return;

    this._apiLoading.set(true);
    this._apiError.set(null);

    this.service.uploadDocument(id, docCode, file)
      .pipe(
        finalize(() => this._apiLoading.set(false))
      )
      .subscribe({
        next: (res) => {
          this.updatePartialData(res);
          if (callback) {
            callback();
          }
        },
        error: (err) => {
          console.error('File upload failed:', err);
          this._apiError.set('error.msg-err-sys');
        }
      });
  }

  // Delete document physically
  deleteFile(docCode: string, callback?: () => void) {
    const id = this._idBranchement();
    if (!id) return;

    this._apiLoading.set(true);
    this._apiError.set(null);

    this.service.deleteDocument(id, docCode)
      .pipe(
        finalize(() => this._apiLoading.set(false))
      )
      .subscribe({
        next: (res) => {
          this.updatePartialData(res);
          if (callback) {
            callback();
          }
        },
        error: (err) => {
          console.error('File deletion failed:', err);
          this._apiError.set('error.msg-err-sys');
        }
      });
  }

  // Stage file locally (select file in Step 2)
  selectLocalFile(docCode: string, file: File) {
    const list = this._formData().piecesJointes || [];
    const updatedList = list.map(doc => {
      if (doc.code === docCode) {
        return {
          ...doc,
          name: file.name,
          size: file.size,
          uploaded: true,
          file: file // Store the local file object
        };
      }
      return doc;
    });
    this.updatePiecesJointes(updatedList);
  }

  // Unstage file locally
  removeLocalFile(docCode: string) {
    const list = this._formData().piecesJointes || [];
    const updatedList = list.map(doc => {
      if (doc.code === docCode) {
        if (doc.filePath) {
          // It was already persisted, call backend delete
          this.deleteFile(docCode);
        }
        return {
          ...doc,
          name: '',
          size: undefined,
          uploaded: false,
          file: undefined,
          filePath: undefined
        };
      }
      return doc;
    });
    this.updatePiecesJointes(updatedList);
  }

  // Validate and Submit Connection Request (Step 3 final submit with deferred uploads)
  validateDemande(isCertified: boolean, callback?: () => void, errorCallback?: (errMsg: string) => void) {
    const id = this._idBranchement();
    if (!id) return;

    const data = this._formData();
    if (data.nature === 'SIMPLE_BRANCHEMENT' && data.optionSonede === 'EXISTANT') {
      if (this._verificationStatus() !== 'success') {
        console.warn('Cannot validate demand: SONEDE verification has not succeeded.');
        return;
      }
    }

    this._isSubmitting.set(true);
    this._submitError.set(null);

    // Get all files staged locally that need to be uploaded
    const localDocs = (data.piecesJointes || []).filter(d => d.uploaded && d.file);

    const performValidation = () => {
      this.service.validateDemande(id, isCertified)
        .pipe(
          finalize(() => this._isSubmitting.set(false))
        )
        .subscribe({
          next: (res) => {
            console.log('Demande validated successfully:', res);
            if (callback) {
              callback();
            }
          },
          error: (err) => {
            console.error('Validation failed:', err);
            const errMsg = err.error?.message || 'Erreur lors de la validation.';
            this._submitError.set(errMsg);
            if (errorCallback) {
              errorCallback(errMsg);
            }
          }
        });
    };

    if (localDocs.length > 0) {
      // First upload all local files sequentially to avoid MongoDB ReplaceOne race conditions
      const uploads = localDocs.map(d => this.service.uploadDocument(id, d.code, d.file!));

      concat(...uploads).pipe(
        toArray()
      ).subscribe({
        next: (results) => {
          console.log('All local documents uploaded sequentially successfully:', results);
          // Update store file state with the last result (which contains the fully updated ListDocument)
          const lastResult = results[results.length - 1];
          if (lastResult) {
            this.updatePartialData(lastResult);
          }
          // Clear local file references now that they are uploaded
          const clearedDocs = (this._formData().piecesJointes || []).map(d => ({
            ...d,
            file: undefined
          }));
          this.updatePiecesJointes(clearedDocs);

          // Proceed to validation
          performValidation();
        },
        error: (err) => {
          console.error('One or more document uploads failed:', err);
          this._isSubmitting.set(false);
          const errMsg = err.error?.message || 'Erreur lors du téléchargement des pièces jointes.';
          this._submitError.set(errMsg);
          if (errorCallback) {
            errorCallback(errMsg);
          }
        }
      });
    } else {
      // No documents to upload, perform validation immediately
      performValidation();
    }
  }

  reset() {
    this._currentStep.set(0);
    this._validationTriggered.set(0);
    this._stepValidity.set([false, false, false]);

    this._isSubmitting.set(false);
    this._submitError.set(null);
    this._idBranchement.set(null);
    this._draftNumber.set(null);

    this._apiLoading.set(false);
    this._apiError.set(null);
    this._apiSuccess.set(null);
    this._isLockedFields.set(false);
    this._verificationStatus.set('idle');

    this._formData.set({
      nature: 'SIMPLE_BRANCHEMENT',
      optionSonede: 'EXISTANT',
      prenom: '',
      nom: '',
      cin: '',
      telephone: '',
      email: '',
      adresse: '',
      codePostal: '',
      referenceSonede: '',
      referenceOnas: '',
      referenceLotissement: '',
      nombreLots: undefined,
      codeArrondissement: '',
      proprietaire: '',
      categorie: 'PARTICULIER_DOMESTIQUE',
      execution: 'ONAS',
      piecesJointes: []
    });
  }

  resetWorkflow() {
    this.reset();
  }
}
