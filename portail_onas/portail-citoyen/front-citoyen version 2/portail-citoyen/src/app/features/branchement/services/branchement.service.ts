import { Injectable } from '@angular/core';
import { Observable, of, throwError } from 'rxjs';
import { delay, catchError, map } from 'rxjs/operators';
import { DemandeBranchement } from '../models/branchement.models';
import { BaseApiService } from '../../../core/services/base-api.service';
import { environment } from '@/environments/environment';

const LEGACY_CATEGORY_MAP: Record<string, string> = {
  'PARTICULIER': 'PARTICULIER_DOMESTIQUE',
  'INDUSTRIEL_TOURISTIQUE': 'INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES',
  'BON_COMMANDE': 'ADMINISTRATION_BONCOMMANDE',
  'LOTISSEMENT': 'LOTISSEMENT'
};

const FRONTEND_TO_BACKEND_CATEGORY_MAP: Record<string, string> = {
  'PARTICULIER_DOMESTIQUE': 'PARTICULIER',
  'INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES': 'INDUSTRIEL_TOURISTIQUE',
  'ADMINISTRATION_BONCOMMANDE': 'BON_COMMANDE',
  'LOTISSEMENT': 'LOTISSEMENT'
};

@Injectable({
  providedIn: 'root',
})
export class BranchementService extends BaseApiService {
  /**
   * Fetch SONEDE client and address information by reference
   * Mock fallback if Oracle/SIC is not implemented on backend
   */
  // DEV ONLY - remove before production
  private readonly ENABLE_DEV_SONEDE_MOCK = environment.enableDevSonedeMock;

  fetchSonede(reference: string): Observable<Partial<DemandeBranchement>> {
    const normalizedReference = reference?.trim() ?? '';

    return this.get<any>(
      `/Branchement/recherche-sonede/${encodeURIComponent(normalizedReference)}`
    ).pipe(
      map((res) => {
        if (!res?.success) {
          const message =
            res?.message?.trim() ||
            'Service SIC momentanément indisponible.';

          const normalizedMessage = message.toLowerCase();

          const isReferenceNotFound =
            normalizedMessage.includes('référence sonede introuvable') ||
            normalizedMessage.includes('reference sonede introuvable') ||
            normalizedMessage.includes('référence incorrecte') ||
            normalizedMessage.includes('reference incorrecte');

          throw {
            isBusinessError: isReferenceNotFound,
            message,
            status: 200
          };
        }

        return {
          nom: res.nom || '',
          prenom: res.prenom || '',
          cin:
            res.referencePartenaire ||
            res.numPieceIdentite ||
            '',
          telephone: res.telephone || '',
          email: res.email || '',
          adresse: res.adresse || '',
          codePostal: res.codePostal || '',
          referenceSonede:
            res.referenceSonede || normalizedReference,
          codeArrondissement: res.codeArrondissement || '',
          proprietaire:
            res.proprietaireSonede ||
            res.proprietaire ||
            ''
        } as Partial<DemandeBranchement>;
      }),

      catchError((error) => {
        console.error(
          'GET /api/Branchement/recherche-sonede failed. Error:',
          error
        );

        /*
         * Cas volontairement réservé au test d’une référence inexistante.
         * Le mock ne doit pas remplir le formulaire dans ce cas.
         */
        const isExplicitNotFoundTest =
          normalizedReference === '' ||
          normalizedReference === '999' ||
          normalizedReference.toLowerCase() === 'notfound';

        if (isExplicitNotFoundTest) {
          return throwError(() => ({
            isBusinessError: true,
            message: 'Référence SONEDE introuvable.',
            status: 200
          }));
        }

        /*
         * Une vraie erreur métier, comme une référence inexistante,
         * reste affichée au citoyen et ne déclenche pas le mock.
         */
        if (error?.isBusinessError) {
          return throwError(() => error);
        }

        /*
         * DEV : en cas d’erreur technique SIC, le JSON mock est retourné.
         */
        if (this.ENABLE_DEV_SONEDE_MOCK) {
          console.warn(
            'DEV ONLY: SIC unavailable. Returning temporary SONEDE mock.',
            {
              reference: normalizedReference,
              originalError: error
            }
          );

          return of({
            nom: 'Ben Foulen',
            prenom: 'Foulen',
            cin: '14327217',
            telephone: '55838053',
            email: 'test.sonede@dev.local',
            adresse: 'Adresse test développement',
            codePostal: '1002',
            referenceSonede: normalizedReference,
            codeArrondissement: '211500',
            proprietaire: 'Ben Foulen Foulen'
          } as Partial<DemandeBranchement>);
        }

        /*
         * Production : aucun mock, retour d’une erreur technique structurée.
         */
        return throwError(() => ({
          isBusinessError: false,
          status: error?.status || 500,
          message:
            error?.message ||
            'Service SIC momentanément indisponible.'
        }));
      })
    );
  }

  /**
   * Fetch ONAS client and address information by previous connection reference
   */
  fetchOnas(reference: string): Observable<Partial<DemandeBranchement>> {
    return this.get<Partial<DemandeBranchement>>(`/fetch-onas/${reference}`).pipe(
      catchError((error) => {
        console.warn('GET /api/fetch-onas failed, executing mock fallback. Error:', error);

        if (reference === '999' || reference.toLowerCase() === 'notfound' || reference.trim() === '') {
          return throwError(() => new Error('SA1'));
        }
        if (reference === '888' || reference.toLowerCase() === 'error' || reference.toLowerCase() === 'offline') {
          return throwError(() => new Error('SA2'));
        }

        return of({
          nom: 'Trabelsi',
          prenom: 'Amira',
          cin: '09876543',
          telephone: '22334455',
          email: 'amira.trabelsi@email.tn',
          adresse: '45 Avenue Habib Bourguiba, Ariana',
          codePostal: '2080',
          referenceOnas: reference
        }).pipe(delay(800));
      })
    );
  }

  /**
   * Get Branchement by ID from backend (for Step 3 recap loading)
   */
  getById(id: string): Observable<any> {
    return this.get<any>(`/Branchement/${id}`).pipe(
      map(res => this.mapDto(res))
    );
  }

  /**
   * Get all demandes submitted or in draft for the connected citizen
   */
  getMesDemandes(filters: {
    numeroDemande?: string;
    etat?: string;
    nature?: string;
    categorie?: string;
    contrat?: string;
    dateDebut?: string;
    dateFin?: string;
  } = {}): Observable<any[]> {
    let params: any = {};
    if (filters.numeroDemande) params.numeroDemande = filters.numeroDemande;
    if (filters.etat) params.etat = filters.etat;
    if (filters.nature) params.nature = filters.nature;

    let catFilter = filters.categorie;
    if (catFilter && FRONTEND_TO_BACKEND_CATEGORY_MAP[catFilter]) {
      catFilter = FRONTEND_TO_BACKEND_CATEGORY_MAP[catFilter];
    }
    if (catFilter) params.categorie = catFilter;

    if (filters.contrat) params.contrat = filters.contrat;
    if (filters.dateDebut) params.dateDebut = filters.dateDebut;
    if (filters.dateFin) params.dateFin = filters.dateFin;

    return this.get<any[]>('/Branchement/mes-demandes', params).pipe(
      map(list => (list || []).map(item => this.mapDto(item)))
    );
  }

  /**
   * Securely retrieve document file blob from the backend
   */
  getDocumentBlob(idBranchement: string, codeDocument: string, download = false, stage?: string): Observable<Blob> {
    const params: any = { download: download.toString() };
    if (stage) {
      params.stage = stage;
    }
    return this.http.get(`${this.baseUrl}/Branchement/document/${idBranchement}/${codeDocument}`, {
      params,
      responseType: 'blob'
    });
  }

  private mapDto(res: any): any {
    if (!res) return res;
    let category = res.categorie;
    if (category && LEGACY_CATEGORY_MAP[category]) {
      category = LEGACY_CATEGORY_MAP[category];
    }
    return {
      ...res,
      categorie: category,
      proprietaire: res.proprietaireSonede || res.proprietaire || ''
    };
  }

  /**
   * Submit the connection request draft to the backend
   * POST /api/Branchement/draft
   */
  saveDraft(data: Partial<DemandeBranchement>): Observable<any> {
    const payload: any = { ...data };
    if (payload.categorie && FRONTEND_TO_BACKEND_CATEGORY_MAP[payload.categorie]) {
      payload.categorie = FRONTEND_TO_BACKEND_CATEGORY_MAP[payload.categorie];
    }
    if (data.proprietaire !== undefined) {
      payload.proprietaireSonede = data.proprietaire;
      payload.proprietaire = data.proprietaire;
    }
    if (payload.piecesJointes) {
      payload.piecesJointes = payload.piecesJointes.map((f: any) => ({
        code: f.code,
        name: f.name,
        size: f.size
      })) as any;
    }

    return this.post<any>('/Branchement/draft', payload).pipe(
      map(res => this.mapDto(res))
    );
  }

  /**
   * Upload physical file to disk
   * POST /api/Branchement/{id}/upload/{documentCode}
   */
  uploadDocument(id: string, documentCode: string, file: File): Observable<any> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.post<any>(`/Branchement/${id}/upload/${documentCode}`, formData).pipe(
      map(res => this.mapDto(res))
    );
  }

  /**
   * Delete physical file from disk
   * DELETE /api/Branchement/{id}/upload/{documentCode}
   */
  deleteDocument(id: string, documentCode: string, stage?: string): Observable<any> {
    const url = stage
      ? `/Branchement/${id}/upload/${documentCode}?stage=${encodeURIComponent(stage)}`
      : `/Branchement/${id}/upload/${documentCode}`;
    return this.delete<any>(url).pipe(
      map(res => this.mapDto(res))
    );
  }

  /**
   * Validate and submit Connection Request
   * POST /api/Branchement/{id}/validate
   */
  validateDemande(id: string, estCertifie: boolean): Observable<any> {
    return this.post<any>(`/Branchement/${id}/validate`, { estCertifie }).pipe(
      map(res => this.mapDto(res))
    );
  }

  resolveArrondissement(codePostal: string): Observable<{
    success: boolean;
    codePostal: string;
    codeArrondissement: string;
    libelle?: string;
    usedDefault?: boolean;
    message?: string;
  }> {
    return this.get<any>(`/Branchement/resolve-arrondissement`, { codePostal });
  }

  /**
   * Download the official Voirie authorization template
   * GET /api/Branchement/voirie/template
   */
  downloadVoirieTemplate(): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/Branchement/voirie/template`, {
      responseType: 'blob'
    });
  }
}
