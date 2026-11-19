import { createFeatureSelector, createSelector } from '@ngrx/store'
import { InformationUtilisateurState } from './informationUtilisateurState'

export const getAccueilState = createFeatureSelector<
  InformationUtilisateurState
>('accueil')

export const getListRole = createSelector(
  getAccueilState,
  (state: InformationUtilisateurState) => state.listRole,
)

export const getNbreImpayees = createSelector(
  getAccueilState,
  (state: InformationUtilisateurState) => state.nbreImpayees,
)

export const getNbreReclamEnCours = createSelector(
  getAccueilState,
  (state: InformationUtilisateurState) => state.nbreReclamEnCours,
)

export const getNbreReclamEnAnnul = createSelector(
  getAccueilState,
  (state: InformationUtilisateurState) => state.nbreReclamEnAnnul,
)

export const getNbreNotification = createSelector(
  getAccueilState,
  (state: InformationUtilisateurState) => state.nbreNotification,
)

export const getLogged = createSelector(
    getAccueilState,
    (state: InformationUtilisateurState) => state.logged,
  )
