using ObjetMetier.Branchement;
using ObjetMetier.Notifications;
using System.Collections.Generic;
using System.IO;
using ObjetMetier;

namespace IGestionMetier.Branchement
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public interface IGestionBranchement
    {
        Branchement GetById(string id, string username);
        Branchement SaveDraft(Branchement draft, string username);
        Branchement UploadDocument(string id, string docCode, string fileName, Stream fileStream, string contentType, long size, string username);
        Branchement DeleteDocument(string id, string docCode, string username, string stage = null);
        bool ValidateDemande(string id, bool isCertified, string username, out string errorMsg, out List<BranchementDocument> missingDocuments, string lang = "fr");
        List<TypeBranchement> GetTypes();
        List<Branchement> GetMesDemandes(string username, string numeroDemande = null, string etat = null, string nature = null, string categorie = null, string contrat = null, string dateDebut = null, string dateFin = null);
        (Stream FileStream, string MimeType, string FileName) GetDocumentFile(string id, string docCode, string username, string stage = null);
        ProprietaireSonedeInfo RechercheReferenceSonede(string referenceSonede);
        (Stream FileStream, string MimeType, string FileName) GetVoirieTemplate();
    }
}
