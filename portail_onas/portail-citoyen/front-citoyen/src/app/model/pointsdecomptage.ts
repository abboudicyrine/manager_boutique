import { Abonnement } from "./abonnement";
import { Releve } from "./releve";
import { Facture } from "./facture";
import { HistoReclamation } from "./historeclamation";

export class PointsDeComptage{
    idBase? : string;
    reference? : string;
    nameProp? : string;
    adresse? : string;
    etat? : string; //0 Etat branchement
    compteur? : string;//3 Compteur
    etatCpt? : string;//4 Etat compteur
    tournee? : string; //2 Tournée
    ordre? : string;//1 Ordre
    diffReleve? : string;
    dateProchReleve? : string;
    abonnement?: Abonnement;
    usr?:string;
    listReleve?:Releve[];
    listFacture:Facture[];
    listHistoReclamation:HistoReclamation[];
}
