using System;
using System.Collections.Generic;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using ObjetMetier;
using System.Linq;
using MongoDB.Driver;

namespace GestionMetier
{
    public class GestionAdminTrace<T> : IGestionAdminTrace<T> where T : ObjetPersistant
    {
        private readonly MongoRepository _repository = null;

        public GestionAdminTrace(MongoRepository repository)
        {
            _repository = repository;
        }

        public AdminTrace Insert(AdminTrace adminTrace, T tObjectBefore, T tObjetAfter)
        {
            if (tObjectBefore != null)
            {
                tObjetAfter.Id = tObjectBefore.Id;
            }
            if (tObjectBefore != null)
            {
                adminTrace.ObjectBeforeAction = BsonSerializer.Deserialize<BsonDocument>(tObjectBefore.ToJson());
            }

            if (tObjetAfter != null)
            {
                adminTrace.ObjectAfterAction = BsonSerializer.Deserialize<BsonDocument>(tObjetAfter.ToJson());
            }


            adminTrace.DateAction = DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString();

            _repository.adminTraces.InsertOne(adminTrace);
            return adminTrace;
        }

        public List<AdminTrace> ListSelonRecherche(RechercheTrace rechercheTrace)
        {
            List<AdminTrace> list = new List<AdminTrace>();
            FilterDefinition<AdminTrace> filterAdmin = FilterDefinition<AdminTrace>.Empty;
            FilterDefinition<AdminTrace> filterAction = FilterDefinition<AdminTrace>.Empty;
            FilterDefinition<AdminTrace> filterUser = FilterDefinition<AdminTrace>.Empty;
            FilterDefinition<AdminTrace> filterContrat = FilterDefinition<AdminTrace>.Empty;
            if (!string.IsNullOrEmpty(rechercheTrace.Admin))
            {
                filterAdmin = Builders<AdminTrace>.Filter.Eq("Admin", rechercheTrace.Admin);
            }
            if (!string.IsNullOrEmpty(rechercheTrace.Action))
            {
                filterAction = Builders<AdminTrace>.Filter.Eq("IdAction", rechercheTrace.Action);
            }
            if (!string.IsNullOrEmpty(rechercheTrace.User))
            {
                filterUser = Builders<AdminTrace>.Filter.Eq("ObjectBeforeAction.Login", rechercheTrace.User);
            }
            if (!string.IsNullOrEmpty(rechercheTrace.Contrat))
            {
                filterContrat = Builders<AdminTrace>.Filter.Eq("ObjectBeforeAction.ListFactureEncaissee.Contrat", rechercheTrace.Contrat);
            }

            list = _repository.adminTraces.Aggregate()
            .Match(filterAdmin)
            .Match(filterAction)
            .Match(filterUser)
            .Match(filterContrat)
            .ToList();
            list.ForEach(at=>{
                at.ObjectAfterAction=null;
                at.ObjectBeforeAction=null;
            });
            return list;
        }
    }
}