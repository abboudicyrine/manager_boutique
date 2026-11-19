import { Facture } from "../../../core/models/facture.model";

export interface Encaissement {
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
    listFactureEncaissee?: any[]; // Simplified for now
    externalOrderId?: string;
    idForPtt?: string;
    withCarteEdinar?: string;
    externalRef?: string;
    etat?: string;
    erreurPtt?: string;
    responsePtt?: string;
}
