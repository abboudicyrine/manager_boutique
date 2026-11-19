import { HistoRoleClient } from './historoleclient'

export class Utilisateur {
  idString?: string
  reference?: string
  login?: string
  name?: string
  mdp?: string
  adress?: string
  telPers?: string
  cle?: string
  nbreImpayees?: number
  nbreNotification?: number
  nbreReclamEnCours?: number
  nbreReclamEnAnnul?: number
  listRole?: HistoRoleClient[]
  telPro?: string
  codeOnas?: string
  typePieceIdentite?: string
  numPieceIdentite?: string
}
