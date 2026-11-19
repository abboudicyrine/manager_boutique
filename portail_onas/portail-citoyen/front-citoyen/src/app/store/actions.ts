import { createAction, props } from '@ngrx/store'
import { HistoRoleClient } from '../model/historoleclient'

export const loadListRole = createAction(
  '[ListRole] Get listRole success',
  props<{ listRole: HistoRoleClient[] }>(),
)
export const deleteFromListRole = createAction(
  '[ListRole] Delete listRole success',
  props<{ selectedRole: HistoRoleClient }>(),
)
export const loadNbreImpayees = createAction(
  '[NbreImpayees] Get nbreImpayees success',
  props<{ nbreImpayees: number }>(),
)
export const loadNbreReclamEnCours = createAction(
  '[NbreReclamEnCours] Get NbreReclamEnCours success',
  props<{ nbreReclamEnCours: number }>(),
)
export const loadNbreReclamEnAnnul = createAction(
  '[NbreReclamEnAnnul] Get NbreReclamEnAnnul success',
  props<{ nbreReclamEnAnnul: number }>(),
)
export const loadNbreNotification = createAction(
  '[NbreNotification] Get NbreNotification success',
  props<{ nbreNotification: number }>(),
)

export const loadLogged = createAction(
    '[Logged] Get Logged success',
    props<{ logged: boolean }>(),
  )
