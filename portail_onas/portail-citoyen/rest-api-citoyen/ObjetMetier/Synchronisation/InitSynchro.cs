using ObjetMetier;
﻿using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier.Synchronisation
{
    public class InitSynchro
    {
        public Administrateur Administrateur { get; set; }
        public Utilisateur Utilisateur { get; set; }
        public List<SynchronisationObject> ListSynchronisationObject { get; set; }
    }
}
