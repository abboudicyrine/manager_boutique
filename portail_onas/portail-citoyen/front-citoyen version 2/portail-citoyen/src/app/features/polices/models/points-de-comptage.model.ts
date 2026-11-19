import { Abonnement } from "./abonnement.model";
import { Facture } from "../../../core/models/facture.model";
import { HistoReclamation } from "../../../core/models/histo-reclamation.model";

export interface PointsDeComptage {
    idPdl?: string;
    idBase?: string;
    idClient?: string;
    nameProp?: string;
    adresse?: string;
    numImmeuble?: string;
    numPolice?: string;
    arrondissement?: string;
    ville?: string;
    codeOnas?: string;
    nature?: string;
    puit?: string;
    diametrePdl?: string;
    etat?: string;
    datecreation?: string;
    abonnement?: Abonnement;
    listFacture: Facture[];
    listHistoReclamation: HistoReclamation[];
}
