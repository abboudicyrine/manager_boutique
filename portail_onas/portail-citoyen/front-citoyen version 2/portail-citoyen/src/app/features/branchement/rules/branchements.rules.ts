import { NatureDemande, OptionSonede } from '../models/branchement.models';

/**
 * Business Rule: Check if the demand is for a lotissement (developer subdivision)
 */
export function isLotissement(nature?: NatureDemande): boolean {
  return nature === 'LOTISSEMENT';
}

/**
 * Business Rule: Check if the demand is for a first residential connection
 */
export function isSimpleBranchement(nature?: NatureDemande): boolean {
  return nature === 'SIMPLE_BRANCHEMENT';
}

/**
 * Business Rule: Check if a SONEDE water meter reference is required
 */
export function requiresSonedeReference(nature?: NatureDemande, optionSonede?: OptionSonede): boolean {
  return nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT';
}

/**
 * Business Rule: Check if a lotissement reference is required
 */
export function requiresLotissementReference(nature?: NatureDemande): boolean {
  return nature === 'LOTISSEMENT';
}

/**
 * Business Rule: Check if a number of lots is required
 */
export function requiresNombreLots(nature?: NatureDemande): boolean {
  return nature === 'LOTISSEMENT';
}

/**
 * Business Rule: Check if wizard can advance to the next step
 */
export function canGoToNextStep(currentStep: number, totalSteps: number, isCurrentStepValid: boolean): boolean {
  return currentStep < totalSteps - 1 && isCurrentStepValid;
}

/**
 * Business Rule: Check if wizard is currently on the final step
 */
export function isFinalStep(currentStep: number, totalSteps: number): boolean {
  return currentStep === totalSteps - 1;
}
