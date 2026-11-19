using System;
using System.Collections.Generic;
using ObjetMetier;
using ObjetMetier.Branchement;
using BranchementEntity = ObjetMetier.Branchement.Branchement;

namespace IGestionMetier
{
    public interface IGestionBranchement
    {
        List<BranchementEntity> Search(
            string numeroDemande,
            string demandeur,
            string numeroPieceIdentite,
            string nature,
            string categorie,
            string statut,
            string arrondissement,
            string dateDu,
            string dateAu,
            out long totalCount,
            int page,
            int pageSize,
            string adminLogin);

        BranchementEntity GetById(string id, string adminLogin);
        System.Threading.Tasks.Task<BranchementEntity> Validate(string id, string numeroPrestationSic, string adminLogin);
        System.Threading.Tasks.Task<BranchementEntity> UpdateNumeroPrestationSicAsync(string id, string numeroPrestationSic, string motif, string adminLogin);
        BranchementEntity RequestComplement(string id, List<BranchementDocument> documents, string commentaire, string adminLogin);
        BranchementEntity Reject(string id, string motif, string commentaireInterne, string adminLogin);
        BranchementEntity Transfer(string id, string nouvelArrondissement, string motif, string adminLogin);
        (System.IO.Stream FileStream, string MimeType, string FileName) GetDocumentFile(string id, string docCode, string adminLogin);
        System.Threading.Tasks.Task<BranchementEntity> DemanderVoirieAsync(string id, string commentaire, string adminLogin);
        System.Threading.Tasks.Task<BranchementEntity> ValiderVoirieAsync(string id, string commentaire, string adminLogin);
        System.Threading.Tasks.Task<BranchementEntity> RefuserVoirieAsync(string id, string motif, string commentaire, string adminLogin);
    }
}
