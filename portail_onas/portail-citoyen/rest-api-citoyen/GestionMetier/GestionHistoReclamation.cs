using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionHistoReclamation : IGestionHistoReclamation
    {
        private readonly MongoRepository _repository = null;

        private IGestionReclamation gestionReclamation;
        public GestionHistoReclamation(MongoRepository repository)
        {
            _repository = repository;
        }
        public GestionHistoReclamation(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }

        public List<HistoReclamation> ListAnnuleesByClient(string idClient)
        {
            var filter = (Builders<HistoReclamation>.Filter.Eq("IdClient", idClient) & Builders<HistoReclamation>.Filter.Eq("Etat", "0"));
            return _repository.historeclamations.Find(filter).ToList();
        }

        public List<HistoReclamation> ListByPdl(string idPdl, string login)
        {
            gestionReclamation = new GestionReclamation(_repository);
            List<Reclamation> listReclam = gestionReclamation.ListByPdlAndUser(idPdl, login);
            List<HistoReclamation> listAllHReclam = new List<HistoReclamation>();
            listReclam.ForEach(r =>
            {
                listAllHReclam.Add(new HistoReclamation
                {
                    Datecreation = r.Datecreation,
                    Etat = r.Etat,
                    IdPdl = r.IdPdl,
                    Numero = "-----",
                    Type = r.Type
                });
            });
            var filter = Builders<HistoReclamation>.Filter.Eq("IdPdl", idPdl);
            List<HistoReclamation> listHReclam = _repository.historeclamations.Find(filter).ToList();
            listAllHReclam.AddRange(listHReclam);
            return listAllHReclam;
        }

        public List<HistoReclamation> ListEnCoursByClient(string idClient)
        {
            var filter = (Builders<HistoReclamation>.Filter.Eq("IdClient", idClient) & Builders<HistoReclamation>.Filter.Eq("Etat", "1"));
            return _repository.historeclamations.Find(filter).ToList();
        }

        public int NbreAnnulByClient(string idClient)
        {
            var filter = (Builders<HistoReclamation>.Filter.Eq("IdClient", idClient) & Builders<HistoReclamation>.Filter.Eq("Etat", "0"));
            return _repository.historeclamations.Find(filter).ToList().Count;
        }

        public int NbreEnCoursByClient(string idClient)
        {
            var filter = (Builders<HistoReclamation>.Filter.Eq("IdClient", idClient) & Builders<HistoReclamation>.Filter.Eq("Etat", "1"));
            return _repository.historeclamations.Find(filter).ToList().Count;
        }

        public int NbreAnnulByUtilisateur(string login)
        {
            var filter = (Builders<HistoReclamation>.Filter.Eq("Usr", login) & Builders<HistoReclamation>.Filter.Eq("Etat", "0"));
            return _repository.historeclamations.Find(filter).ToList().Count;
        }

        public int NbreEnCoursByUtilisateur(string login)
        {
            gestionReclamation = new GestionReclamation(_repository);
            int nbreReclam = gestionReclamation.CountByUser(login);
            var filter = (Builders<HistoReclamation>.Filter.Eq("Usr", login) & Builders<HistoReclamation>.Filter.Eq("Etat", "1"));
            return _repository.historeclamations.Find(filter).ToList().Count + nbreReclam;
        }

        public List<HistoReclamation> ListAnnuleesByUser(string login)
        {
            var filter = (Builders<HistoReclamation>.Filter.Eq("Usr", login) & Builders<HistoReclamation>.Filter.Eq("Etat", "0"));
            return _repository.historeclamations.Find(filter).ToList();

        }

        public List<HistoReclamation> ListEnCoursByUser(string login)
        {
            gestionReclamation = new GestionReclamation(_repository);
            List<Reclamation> listReclam = gestionReclamation.ListByUser(login);
            List<HistoReclamation> listAllHReclam = new List<HistoReclamation>();
            listReclam.ForEach(r =>
            {
                listAllHReclam.Add(new HistoReclamation
                {
                    Datecreation = r.Datecreation,
                    Etat = r.Etat,
                    IdPdl = r.IdPdl,
                    Numero = "-----",
                    Type = r.Type,
                    Commentaire = r.Commentaire
                });
            });
            var filter = (Builders<HistoReclamation>.Filter.Eq("Usr", login) & Builders<HistoReclamation>.Filter.Eq("Etat", "1"));
            List<HistoReclamation> listHReclam = _repository.historeclamations.Find(filter).ToList();
            listAllHReclam.AddRange(listHReclam);
            return listAllHReclam;
        }

        public void CreateMany(List<HistoReclamation> ListHistoReclamation)
        {
            if (ListHistoReclamation.Count > 0)
                _repository.historeclamations.InsertMany(ListHistoReclamation);
        }

        public void DeleteAll()
        {
            var filter = new FilterDefinitionBuilder<HistoReclamation>().Empty;
            _repository.historeclamations.DeleteMany(filter);
        }

        public void DeleteByUser(string login)
        {
            _repository.historeclamations.DeleteMany(h => h.Usr == login);
        }

        public void DeleteByContrat(string contrat)
        {
            _repository.historeclamations.DeleteMany(h => h.Contrat == contrat);
        }

        public void DeleteByUserAndContrat(string login, string idPdl)
        {
            _repository.historeclamations.DeleteMany(f => f.Usr == login && f.IdPdl == idPdl);

        }

        public List<HistoReclamation> ListByPdlAndUsr(string idPdl, string login)
        {
            gestionReclamation = new GestionReclamation(_repository);
            List<Reclamation> listReclam = gestionReclamation.ListByUser(login);
            List<HistoReclamation> listAllHReclam = new List<HistoReclamation>();
            listReclam.ForEach(r =>
            {
                listAllHReclam.Add(new HistoReclamation
                {
                    Datecreation = r.Datecreation,
                    Etat = r.Etat,
                    IdPdl = r.IdPdl,
                    Numero = "-----",
                    Type = r.Type
                });
            });
            var filter = (Builders<HistoReclamation>.Filter.Eq("IdPdl", idPdl) &
            Builders<HistoReclamation>.Filter.Eq("Usr", login));
            List<HistoReclamation> listHReclam = _repository.historeclamations.Find(filter).ToList();
            listAllHReclam.AddRange(listHReclam);
            return listAllHReclam;
        }
    }
}