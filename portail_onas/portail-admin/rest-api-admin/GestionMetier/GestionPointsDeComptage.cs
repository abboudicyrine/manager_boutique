using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ObjetMetier;
using System.Linq;

namespace GestionMetier {
    public class GestionPointsDeComptage : IGestionPointsDeComptage {
        private readonly MongoRepository _repository = null;
        private IGestionAbonnement _gestionAbonnement;
        private IGestionFacture _gestionFacture;
        private IGestionReleve _gestionReleve;
        private IGestionHistoReclamation _gestionHistoReclamation;
        private IGestionHistoRoleClient _gestionHistoRoleClient;
        public GestionPointsDeComptage (MongoRepository repository) {
            _repository = repository;
        }
        public GestionPointsDeComptage (IOptions<Settings> settings) {
            _repository = new MongoRepository (settings);

        }

        public PointsDeComptage GetByIdBase (string idBase) {
            var filter = Builders<PointsDeComptage>.Filter.Eq ("IdBase", idBase);
            return _repository.pointsdecomptages.Find (filter).FirstOrDefault ();
        }

        public PointsDeComptage GetByIdBaseAndUsr (string idBase, string usr) {
            var filter = (Builders<PointsDeComptage>.Filter.Eq ("IdBase", idBase) &
            Builders<PointsDeComptage>.Filter.Eq ("Usr", usr));
            return _repository.pointsdecomptages.Find (filter).FirstOrDefault ();
        }

        public PointsDeComptage GetByIdWithAllDetails (string idBase, string idClient) {
            _gestionAbonnement = new GestionAbonnement (_repository);
            _gestionFacture = new GestionFacture (_repository);
            _gestionReleve = new GestionReleve (_repository);
            _gestionHistoReclamation = new GestionHistoReclamation (_repository);
            _gestionHistoRoleClient = new GestionHistoRoleClient (_repository);
            if (_gestionHistoRoleClient.ExistByClientAndPdl (idClient, idBase)) {
                PointsDeComptage pc = GetByIdBase (idBase);
                pc.Abonnement = _gestionAbonnement.GetByPdl (idBase);
                pc.ListReleve = _gestionReleve.ListByPdl (idBase);
                pc.ListFacture = _gestionFacture.ListByPdl (idBase);
                pc.ListHistoReclamation = _gestionHistoReclamation.ListByPdl (idBase, idClient);
                return pc;
            } else
                return null;
        }

        public PointsDeComptage GetByIdWithAllDetails2 (string idContrat, string login) {
            _gestionAbonnement = new GestionAbonnement (_repository);
            _gestionFacture = new GestionFacture (_repository);
            _gestionReleve = new GestionReleve (_repository);
            _gestionHistoReclamation = new GestionHistoReclamation (_repository);
            _gestionHistoRoleClient = new GestionHistoRoleClient (_repository);
            _gestionFacture = new GestionFacture (_repository);
            HistoRoleClient hrc = _gestionHistoRoleClient.GetByUserAndContrat (login, idContrat);
            if (hrc != null) {
                PointsDeComptage pc = GetByIdBaseAndUsr (hrc.IdPdl, login);
                pc.Abonnement = _gestionAbonnement.GetByPdlAndUsr (hrc.IdPdl, login);
                pc.ListReleve = _gestionReleve.ListByPdlAndUsr (hrc.IdPdl, login).OrderBy(r=>r.AnneePeriodeForSort).ToList();
                pc.ListFacture = _gestionFacture.ListByPdlAndUsr (hrc.IdPdl, login).OrderBy(f=>f.AnneePeriodeForSort).ToList();
                pc.ListHistoReclamation = _gestionHistoReclamation.ListByPdlAndUsr (hrc.IdPdl, login);
                List<Facture> listFactImp = _gestionFacture.ListImpayeesByUserAndContrat(login, idContrat);
                decimal soldeAbn = 0;
                listFactImp.ForEach(f=>{
                    soldeAbn = soldeAbn + Convert.ToDecimal(f.MntRST);
                });
                pc.Abonnement.SoldeAbn = soldeAbn.ToString();
                return pc;
            } else
                return null;
        }

        public void CreateMany (List<PointsDeComptage> ListPointsDeComptage) {
            if (ListPointsDeComptage.Count > 0)
                _repository.pointsdecomptages.InsertMany (ListPointsDeComptage);
        }

        public void DeleteAll () {
            var filter = new FilterDefinitionBuilder<PointsDeComptage> ().Empty;
            _repository.pointsdecomptages.DeleteMany (filter);
        }

        public void DeleteByUser (string login) {
            _repository.pointsdecomptages.DeleteMany (h => h.Usr == login);
        }

        public void DeleteByPdl (string refPdl) {
            _repository.pointsdecomptages.DeleteMany (h => h.Reference == refPdl);
        }

        public void DeleteByUserAndContrat (string login, string idPdl) {
            _repository.pointsdecomptages.DeleteMany (f => f.Usr == login && f.IdBase == idPdl);
        }
    }
}