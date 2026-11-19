export type NatureDemande = 'SIMPLE_BRANCHEMENT' | 'LOTISSEMENT';
export type OptionSonede = 'EXISTANT' | 'PAS_DE_BRANCHEMENT';
export type CategorieBranchement =
  | 'PARTICULIER_DOMESTIQUE'
  | 'INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES'
  | 'LOTISSEMENT'
  | 'ADMINISTRATION_BONCOMMANDE';
export type ExecutionTravaux = 'ONAS' | 'CLIENT_CONTROLE_ONAS';

export interface PieceJointeMeta {
  code: string;
  name: string;
  size?: number;
  file?: File;
  required?: boolean;
  uploaded?: boolean;
  filePath?: string;
  libelle?: string;
  libelleAr?: string;
  stage?: string;
  mimeType?: string;
  dateCreation?: string;
}

export interface DemandeBranchement {
  nature: NatureDemande;
  optionSonede?: OptionSonede;
  // client info
  nom: string;
  prenom: string;
  demandeur?: string;
  cin: string;
  telephone: string;
  email: string;
  // address info
  adresse: string;
  codePostal: string;
  referenceSonede?: string;
  referenceOnas?: string;
  referenceLotissement?: string;
  nombreLots?: number;
  codeArrondissement?: string;
  proprietaire?: string;
  // works info
  categorie: CategorieBranchement;
  execution: ExecutionTravaux;
  codeType?: string;
  // attachments info
  piecesJointes?: PieceJointeMeta[];
}
