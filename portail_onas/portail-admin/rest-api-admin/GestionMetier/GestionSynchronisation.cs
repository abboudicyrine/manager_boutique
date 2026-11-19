using ObjetMetier.Synchronisation;
﻿using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using GestionMetierGmf;
using GMF.GestionMetierGmf;
using IGestionMetier;
using Microsoft.Extensions.Options;
using ObjetMetier;

namespace GestionMetier {
    public class GestionSynchronisation : IGestionSynchronisation {
        readonly MongoRepository _repository = null;
        IGestionAbonnement _gestionAbonnement;
        IGestionFacture _gestionFacture;
        IGestionHistoReclamation _gestionHistoReclamation;
        IGestionHistoRoleClient _gestionHistoRoleClient;
        IGestionPointsDeComptage _gestionPointsDeComptage;
        IGestionTypesPrestation _gestionTypesPrestation;
        IGestionReleve _gestionReleve;
        IGestionUtilisateur _gestionUtilisateur;
        IGestionTypeSynchronisation _gestionTypeSynchronisation;
        IGestionHistoSynchronisation _gestionHistoSynchronisation;
        IGestionEncaissement _gestionEncaissement;

        GestionGmfAbonnement _gestionGmfAbonnement;
        GestionGmfFacture _gestionGmfFacture;
        GestionGmfHistoReclamation _gestionGmfHistoReclamation;
        GestionGmfHistoRoleClient _gestionGmfHistoRoleClient;
        GestionGmfPointsDeComptage _gestionGmfPointsDeComptage;
        GestionGmfTypePrestation _gestionGmfTypesPrestation;
        GestionGmfReleve _gestionGmfReleve;
        GestionGmfUtilisateur _gestionGmfUtilisateur;
        GestionGmfEncaissement _gestionGmfEncaissement;
        GestionGmfSyntheseAbn _gestionGmfSyntheseAbn;

        public GestionSynchronisation (MongoRepository repository) {
            _repository = repository;
        }

        public GestionSynchronisation (IOptions<Settings> settings) {
            _repository = new MongoRepository (settings);

        }

        public void SynchroniserByUserAndContrat (Abonnement abn) {
            _gestionAbonnement = new GestionAbonnement (_repository);
            _gestionFacture = new GestionFacture (_repository);
            _gestionHistoReclamation = new GestionHistoReclamation (_repository);
            _gestionHistoRoleClient = new GestionHistoRoleClient (_repository);
            _gestionPointsDeComptage = new GestionPointsDeComptage (_repository);
            _gestionReleve = new GestionReleve (_repository);

            _gestionGmfFacture = new GestionGmfFacture ();
            _gestionGmfHistoReclamation = new GestionGmfHistoReclamation ();
            _gestionGmfHistoRoleClient = new GestionGmfHistoRoleClient ();
            _gestionGmfReleve = new GestionGmfReleve ();
            _gestionGmfSyntheseAbn = new GestionGmfSyntheseAbn();

            _gestionHistoRoleClient.DeleteByUserAndContrat (abn.Usr, abn.IdBase);
            _gestionPointsDeComptage.DeleteByUserAndContrat (abn.Usr, abn.IdBase);
            _gestionAbonnement.DeleteByUserAndContrat (abn.Usr, abn.IdBase);
            _gestionReleve.DeleteByUserAndContrat (abn.Usr, abn.IdPdl);
            _gestionFacture.DeleteByUserAndContrat (abn.Usr, abn.IdBase);
            //_gestionHistoReclamation.DeleteByUserAndContrat (abn.Usr, Convert.ToInt32 (abn.IdPdl));

            _gestionHistoRoleClient.CreateMany (_gestionGmfHistoRoleClient.ListHistoRoleClientByUserDepuisGmf (abn.Usr, Convert.ToInt32 (abn.IdBase)));
            SyntheseAbn syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlByUserDepuisGmf(abn.Usr, Convert.ToInt32 (abn.IdBase));
            _gestionPointsDeComptage.CreateMany (syntheseAbn.ListPointsDeComptage);
            _gestionAbonnement.CreateMany (syntheseAbn.ListAbonnement);
            _gestionReleve.CreateMany (_gestionGmfReleve.ListReleveByUserDepuisGmf (abn.Usr, Convert.ToInt32 (abn.IdPdl)));
            _gestionFacture.CreateMany (_gestionGmfFacture.ListHistoFacturesByUserDepuisGmf (abn.Usr, Convert.ToInt32 (abn.IdBase)));
            _gestionFacture.CreateMany (_gestionGmfFacture.ListImpayeesByUserDepuisGmf (abn.Usr, Convert.ToInt32 (abn.IdBase)));
            //_gestionHistoReclamation.CreateMany (_gestionGmfHistoReclamation.ListReclamationByUserDepuisGmf (abn.Usr, Convert.ToInt32 (abn.IdPdl)));
        }
    }
}