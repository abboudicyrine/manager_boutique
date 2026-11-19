using ObjetMetier.Synchronisation;
using System.Collections.Generic;
using IGestionMetier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ObjetMetier;

namespace AdminWebApi.Controllers {
    [Produces ("application/json")]
    [Route ("api/[controller]"), Authorize]
    public class ReclamationController {
        private readonly IGestionReclamation _gestionReclamation;

        public ReclamationController (IGestionReclamation gestionReclamation) {
            _gestionReclamation = gestionReclamation;
        }

        [HttpGet, Route ("listactivepoursynchro")]
        public List<Reclamation> ListActivePourSynchro () {
            return _gestionReclamation.ListActivePourSynchro ();
        }

        [HttpPost, Route ("changeetatsynchro")]
        public void ChangeEtatSynchronisation ([FromBody] SynchroReclamation synchroReclamation) {
            _gestionReclamation.ChangeEtatSynchronisation (synchroReclamation);
        }

        [HttpPost, Route ("testsynchroreclam")]
        public Reclamation TestSynchroReclamation () {
            return null;
        }

        [HttpPost, Route ("remplirrefabn"), AllowAnonymous]
        public void RemplirRefAbn () {
            _gestionReclamation.RecupererRefAbn();;
        }
    }
}