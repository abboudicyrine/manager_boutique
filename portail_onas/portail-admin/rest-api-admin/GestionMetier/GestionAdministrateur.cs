using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;
using IGestionMetier;
using MongoDB.Driver;
using MongoDB.Bson;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using System.Linq;

namespace GestionMetier
{
    public class GestionAdministrateur : IGestionAdministrateur
    {
        private readonly MongoRepository _repository = null;
        IGestionAdministrateur _gestionAdministrateur;

        public GestionAdministrateur(MongoRepository repository)
        {
            _repository = repository;
        }


        public Administrateur Authentification(Administrateur administrateur)
        {
            Administrateur admin = new Administrateur();

            try
            {
                admin = _repository.administrateur.Find(new BsonDocument { { "Login", administrateur.Login }, { "Password", administrateur.Password }, }).FirstOrDefault();
                return admin;
            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

        public void ChangeMdp(Administrateur administrateur)
        {
            var filter = Builders<Administrateur>.Filter.Eq("Login", administrateur.Login)
            & Builders<Administrateur>.Filter.Eq("Password", administrateur.Password);
             var update = Builders<Administrateur>.Update
                    .Set(x => x.Password, administrateur.NewPassword);
                _repository.administrateur.UpdateOne(filter, update);
        }

        public List<Administrateur> ListAll()
        {
            try
            {
                return _repository.administrateur.Find(_ => true).SortBy(a => a.Login).ToList();
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public Administrateur InitialisePassword(InitTraced initTraced, string mdpNotHash, string mdp)
        {
            try
            {
                var _gestionAdminTraceAdministrateur = new GestionAdminTrace<Administrateur>(_repository);
                initTraced.administrateur.Login = initTraced.administrateur.Login.ToLower();
                
                var filter = Builders<Administrateur>.Filter.Eq("Login", initTraced.administrateur.Login);
                Administrateur adminBefore = _repository.administrateur.Find(filter).FirstOrDefault();

                Administrateur adminAfter = UtilityObject.DeepCopy(adminBefore);

                if (adminBefore == null)
                {
                    return null;
                }
                else
                {
                    adminAfter.Password = mdp;
                    adminAfter.NewPassword = mdpNotHash;
                    
                    AdminTrace adminTrace = new AdminTrace
                    {
                        Admin = "admin123",
                        DateAction = DateTime.Now.ToString(),
                        Domaine = DomaineEnum.Utilisateur.ToString(),
                        LibelleAction = ActionEnum.InitMdp.ToString(),
                        IdAction = ((int)ActionEnum.InitMdp).ToString()
                    };

                    var updateFilter = Builders<Administrateur>.Filter.Eq("Login", adminAfter.Login);
                    var update = Builders<Administrateur>.Update.Set(x => x.Password, mdp);
                    _repository.administrateur.UpdateOne(updateFilter, update);

                    _gestionAdminTraceAdministrateur.Insert(adminTrace, adminBefore, adminAfter);
                    return adminAfter;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public bool ChangerStatut(Administrateur administrateur)
        {
            try
            {
                FilterDefinition<Administrateur> filter = null;
                if (administrateur.Id != MongoDB.Bson.ObjectId.Empty)
                {
                    filter = Builders<Administrateur>.Filter.Eq(x => x.Id, administrateur.Id);
                }
                else if (!string.IsNullOrEmpty(administrateur.Login))
                {
                    filter = Builders<Administrateur>.Filter.Eq(x => x.Login, administrateur.Login);
                }
                else if (!string.IsNullOrEmpty(administrateur.IdBase))
                {
                    filter = Builders<Administrateur>.Filter.Eq(x => x.IdBase, administrateur.IdBase);
                }

                if (filter == null)
                {
                    return false;
                }

                var admin = _repository.administrateur.Find(filter).FirstOrDefault();
                if (admin == null)
                {
                    return false;
                }

                var update = Builders<Administrateur>.Update.Set(x => x.Statut, administrateur.Statut);
                var result = _repository.administrateur.UpdateOne(filter, update);
                return result.ModifiedCount > 0 || result.MatchedCount > 0;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public bool Update(Administrateur administrateur)
        {
            try
            {
                var filter = Builders<Administrateur>.Filter.Eq(x => x.Id, administrateur.Id);
                var update = Builders<Administrateur>.Update
                    .Set(x => x.Login, administrateur.Login)
                    .Set(x => x.UserName, administrateur.UserName)
                    .Set(x => x.Roles, administrateur.Roles)
                    .Set(x => x.Statut, administrateur.Statut);

                var result = _repository.administrateur.UpdateOne(filter, update);
                return result.ModifiedCount > 0 || result.MatchedCount > 0;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public bool Delete(string id)
        {
            try
            {
                FilterDefinition<Administrateur> filter = null;
                if (MongoDB.Bson.ObjectId.TryParse(id, out ObjectId objectId))
                {
                    filter = Builders<Administrateur>.Filter.Eq(x => x.Id, objectId);
                }
                else
                {
                    filter = Builders<Administrateur>.Filter.Eq(x => x.IdBase, id);
                }

                if (filter == null)
                {
                    return false;
                }

                var result = _repository.administrateur.DeleteOne(filter);
                return result.DeletedCount > 0;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}
