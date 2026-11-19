import { createReducer, on } from '@ngrx/store'
import { InformationUtilisateurState } from './informationUtilisateurState'
import {
  loadListRole,
  deleteFromListRole,
  loadLogged,
  loadNbreImpayees,
  loadNbreNotification,
  loadNbreReclamEnAnnul,
  loadNbreReclamEnCours,
} from './actions'

export const initialState: InformationUtilisateurState = {
  listRole: [],
  nbreImpayees: 0,
  nbreReclamEnCours: 0,
  nbreReclamEnAnnul: 0,
  nbreNotification: 0,
  logged: false,
}

export const reducers = createReducer(
  initialState,
  on(loadListRole, (state, { listRole }) => ({ ...state, listRole })),
  on(deleteFromListRole, (state, { selectedRole }) => {
    let listRole = state.listRole
    const idx = listRole.findIndex((r) => (r.idBase = selectedRole.idBase))
    if (idx >= 0) {
      listRole.splice(idx, 1)
    }
    return { ...state, listRole: listRole }
  }),
  on(loadNbreImpayees, (state, { nbreImpayees }) => ({
    ...state,
    nbreImpayees,
  })),
  on(loadNbreReclamEnCours, (state, { nbreReclamEnCours }) => ({
    ...state,
    nbreReclamEnCours,
  })),
  on(loadNbreReclamEnAnnul, (state, { nbreReclamEnAnnul }) => ({
    ...state,
    nbreReclamEnAnnul,
  })),
  on(loadNbreNotification, (state, { nbreNotification }) => ({
    ...state,
    nbreNotification,
  })),
  on(loadLogged, (state, { logged }) => ({
    ...state,
    logged,
  })),
)
