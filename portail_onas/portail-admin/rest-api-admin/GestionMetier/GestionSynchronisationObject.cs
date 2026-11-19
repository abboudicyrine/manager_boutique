using ObjetMetier.Synchronisation;
using IGestionMetier;
using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace GestionMetier
{
    public class GestionSynchronisationObject : IGestionSynchronisationObject
    {
        private readonly MongoRepository _repository = null;
        private IGestionTypeSynchronisation _gestionTypeSynchronisation;
        private IGestionSynchronisation _gestionSynchronisation;
        private IGestionHistoRoleClient _gestionHistoRoleClient;
        private IGestionAdminTrace<TypeSynchronisation> _gestionAdminTrace;
      

        public GestionSynchronisationObject(MongoRepository repository)
        {
            _repository = repository;
        }

        public List<SynchronisationObject> ListByRange(int deb, int fin)
        {
            List<SynchronisationObject> listSynchronisationObject = new List<SynchronisationObject>();
            SynchronisationObject synchroObject = null;
            int id = 0;
            foreach (DomaineEnum enum1 in Enum.GetValues(typeof(DomaineEnum)))
            {
                id = (int)enum1;
                if(id>=deb && id <= fin)
                {
                    synchroObject = new SynchronisationObject
                    {
                        Id = id,
                        ViewValue = enum1.ToString()
                    };

                    listSynchronisationObject.Add(synchroObject);
                }
            }
            return listSynchronisationObject;
        }

        public bool SynchronisationByAdmin(InitSynchro initSynchro)
        {
            bool returnFunc = false;
            Abonnement abonnement = null;
            AdminTrace adminTrace = null;
           
            try
            {
                if (initSynchro.Utilisateur != null)
                {
                    _gestionSynchronisation = new GestionSynchronisation(_repository);
                    _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
                    IEnumerable<HistoRoleClient> lstHistoRole= _gestionHistoRoleClient.ListByUser(initSynchro.Utilisateur.Login);
                    foreach(var item in lstHistoRole)
                    {
                        abonnement = new Abonnement
                        {
                            Usr = item.Usr,
                            IdBase = item.IdBase,
                            IdPdl = item.IdPdl
                        };
                        _gestionSynchronisation.SynchroniserByUserAndContrat(abonnement);
                    }

                    adminTrace = new AdminTrace
                    {
                        Admin = initSynchro.Administrateur.Login,
                        DateAction = DateTime.Now.ToString(),
                        Domaine = DomaineEnum.Compte.ToString(),
                        IdAction = ((int)ActionEnum.ForcerSynchroByUser).ToString(),
                        LibelleAction = ActionEnum.ForcerSynchroByUser.ToString()
                    };
                        _gestionAdminTrace.Insert(adminTrace, null, null);
                    
                    returnFunc = true;
                }
                else
                {
                    _gestionTypeSynchronisation = new GestionTypeSynchronisation(_repository);
                    foreach (SynchronisationObject item in initSynchro.ListSynchronisationObject)
                    {                    
                        _gestionTypeSynchronisation.UpdateForceTrace(item);
                    }

                    returnFunc = true;
                }

                return returnFunc;
            }
            catch (Exception ex)
            {
                return returnFunc;
                throw ex;
            }
        }
   

    }
}
