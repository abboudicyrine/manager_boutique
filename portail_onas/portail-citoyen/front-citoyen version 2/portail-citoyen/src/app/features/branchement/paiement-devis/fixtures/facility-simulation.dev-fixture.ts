// TODO ONAS: REMOVE FACILITY DEV SIMULATION BEFORE PRODUCTION DELIVERY
// Temporary DEV fixture for offline SIC facility simulation when Oracle is unreachable outside ONAS office network.

import { FacilitySimulationResult } from '../models/paiement-devis.model';

export const FACILITY_DEV_FIXTURE_SCENARIOS = {
  NO_ADVANCE: {
    CREDIT_AMOUNT: 977.800,
    CAPITAL_AMOUNT: 111.114,
    INTEREST_AMOUNT: 11.111,
    INSTALLMENT_COUNT: 8,
    INSTALLMENT_AMOUNT: 122.225
  },
  WITH_ADVANCE: {
    CREDIT_AMOUNT: 777.800,
    CAPITAL_AMOUNT: 88.386,
    INTEREST_AMOUNT: 8.839,
    INSTALLMENT_COUNT: 8,
    INSTALLMENT_AMOUNT: 97.225
  }
} as const;

/**
 * Creates a dev mock simulation result using developer-entered input values
 * and fixed fixture scenario outputs without performing local financial math in the PDF.
 */
export function createDevFacilitySimulation(
  totalAmount: number,
  firstPaymentAmount: number,
  durationYears: number
): FacilitySimulationResult {
  const scenario = firstPaymentAmount > 0 
    ? FACILITY_DEV_FIXTURE_SCENARIOS.WITH_ADVANCE 
    : FACILITY_DEV_FIXTURE_SCENARIOS.NO_ADVANCE;

  return {
    valid: true,
    validationMessages: [],
    totalAmount: totalAmount,
    firstPaymentAmount: firstPaymentAmount,
    durationYears: durationYears,
    creditAmount: scenario.CREDIT_AMOUNT,
    capitalAmount: scenario.CAPITAL_AMOUNT,
    interestAmount: scenario.INTEREST_AMOUNT,
    installmentCount: durationYears ? durationYears * 4 : scenario.INSTALLMENT_COUNT,
    installmentAmount: scenario.INSTALLMENT_AMOUNT,
    interestRate: 7.0,
    minimumFirstPayment: 0,
    quarterlyDetails: []
  };
}
