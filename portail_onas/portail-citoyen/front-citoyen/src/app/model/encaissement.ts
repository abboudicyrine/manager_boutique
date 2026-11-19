import { Facture } from "./facture";
import { FactureEncaissee } from "./factureencaissee";

export class Encaissement {
  idString?: string;
  idBase?: string;
  idClient?: string;
  usr?: string;
  autorisation?: string;
  montant?: string;
  dateEnc?: string;
  listFacture?: string;
  listNetAPayer?: string;
  listFact?: Facture[];
  type?: string;
  listFactureEncaissee?: FactureEncaissee[];
  externalOrderId?: string;
  idForPtt?: string;
  withCarteEdinar?: string;
  etat?: string;
  erreurPtt?: string;
  responsePtt?: string;
}
