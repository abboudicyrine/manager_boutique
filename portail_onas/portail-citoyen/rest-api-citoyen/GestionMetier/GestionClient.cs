using IGestionMetier;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using System.Threading.Tasks;
using MongoDB.Driver;
using MongoDB.Bson;

namespace GestionMetier
{
    public class GestionClient : IGestionClient
    {
        private readonly MongoRepository _repository = null;

        public GestionClient(MongoRepository repository)
        {
            _repository = repository;
        }

        public GestionClient(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }


        public Client Authentification(string login, string mdp)
        {
            
            /*
            Client client = _repository.clients.Find(new BsonDocument { { "Reference", login }, { "Mdp", mdp }, }).FirstOrDefault();
            if(client!= null)
            {
                client.NbreImpayees = _gestionFacture.NbreImpayeesByClient(client.IdBase);
                client.NbreReclamEnCours = _gestionHistoReclamation.NbreEnCoursByClient(client.IdBase);
                client.NbreReclamEnAnnul = _gestionHistoReclamation.NbreAnnulByClient(client.IdBase);
                client.NbreNotification = 0;
            }
            return client;
            */
            return null;
        }
    }
}
