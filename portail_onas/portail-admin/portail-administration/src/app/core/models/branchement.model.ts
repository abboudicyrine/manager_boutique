export type NatureDemande = 'SIMPLE_BRANCHEMENT' | 'DEUXIEME_BRANCHEMENT' | 'LOTISSEMENT';
export type OptionSonede = 'EXISTANT' | 'PAS_DE_BRANCHEMENT';
export type CategorieBranchement = 
  | 'PARTICULIER' 
  | 'COMMERCIAL' 
  | 'INDUSTRIEL' 
  | 'TOURISTIQUE' 
  | 'BUREAU' 
  | 'DEPOT' 
  | 'ATELIER' 
  | 'ADMINISTRATION' 
  | 'AUTRE';
export type ExecutionTravaux = 'ONAS' | 'CLIENT_CONTROLE_ONAS';

export interface PieceJointeDto {
  documentId?: string;
  code: string;
  name?: string;
  size?: number;
  required?: boolean;
  uploaded?: boolean;
  libelle?: string;
  libelleAr?: string;
  mimeType?: string;
  dateCreation?: string;
  filePath?: string;
  stage?: string;
}

export interface PagedResultDto<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface BranchementAdminListDto {
  id: string;
  numeroDemande?: string;
  demandeur?: string;
  nom?: string;
  prenom?: string;
  typePieceIdentite?: string;
  numeroPieceIdentite?: string;
  nature: NatureDemande;
  categorie: CategorieBranchement;
  codeArrondissement?: string;
  libelleArrondissement?: string;
  dateDepot?: string;
  statut?: string;
  etat?: string;
  statutPaiement?: string;
  statutDocuments?: string;
  statutVoirie?: string;
  proprietaireSonede?: string;
}

export interface BranchementAdminDetailDto extends BranchementAdminListDto {
  optionSonede?: OptionSonede;
  referenceSonede?: string;
  referenceLotissement?: string;
  nombreLots?: number;
  execution?: ExecutionTravaux;
  telephone?: string;
  email?: string;
  adresse?: string;
  codePostal?: string;
  piecesJointes?: PieceJointeDto[];
  
  // Workflow fields present on Branchement model
  dateValidation?: string;
  numeroPrestationSic?: string;
  motifRejet?: string;
  commentaireRejet?: string;
  commentaireComplement?: string;
  motifTransfert?: string;
  motifRejetVoirie?: string;
  dateDemandeVoirie?: string;
  dateValidationVoirie?: string;
  historique?: BranchementHistoryEntryDto[];
  facilityPayment?: FacilityPaymentAdminDto;
}

export interface FacilityCommitmentDocumentAdminDto {
  id: string;
  fileName: string;
  contentType: string;
  size?: number;
  uploadedAt?: string;
  isAvailable: boolean;
}

export interface FacilityPaymentAdminDto {
  paymentMethod: string;
  status: string;
  totalAmount: number;
  firstPaymentAmount: number;
  creditAmount: number;
  capitalAmount: number;
  interestAmount: number;
  interestRate?: number;
  durationYears: number;
  installmentCount: number;
  installmentAmount: number;
  validatedAt?: string;
  commitmentDocument?: FacilityCommitmentDocumentAdminDto;
}

export interface BranchementHistoryEntryDto {
  dateAction: string;
  statutPrecedent?: string;
  statutNouveau?: string;
  operatorId?: string;
  operatorLogin?: string;
  operatorDisplayName?: string;
  action: string;
  commentaire?: string;
  commentaireInterne?: string;
}

export interface AdminDevisDto {
  id: string;
  sicDevisId: string;
  referenceDevis: string;
  typeDevis: string;
  libelleDevisSic?: string;
  montant: number;
  devise: string;
  dateDevis: string;
  dateExpiration?: string;
  isExpired: boolean;
  validatedByOffice: boolean;
  dateValidationOffice?: string;
  isActive: boolean;
  canValidateByOffice: boolean;
  statut: 'VALID' | 'EXPIRED' | 'VALIDATED_BY_OFFICE' | 'REMPLACE' | string;
  hasPdf: boolean;
}
