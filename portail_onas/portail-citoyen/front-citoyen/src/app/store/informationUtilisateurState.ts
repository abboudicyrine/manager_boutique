import { HistoRoleClient } from '../model/historoleclient'

export interface InformationUtilisateurState {
  listRole: HistoRoleClient[]
  nbreImpayees: number
  nbreReclamEnCours: number
  nbreReclamEnAnnul: number
  nbreNotification: number
  logged:boolean
}
