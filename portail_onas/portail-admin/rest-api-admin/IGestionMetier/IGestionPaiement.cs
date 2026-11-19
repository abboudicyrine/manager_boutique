using System;
using System.Collections.Generic;
using System.Text;

namespace IGestionMetier
{
    public interface IGestionPaiement
    {
        string GetMontantEncaissementByRefe(string reference);
        bool UpdateReponseSps(string reference, string reponseSps);
        bool UpdateEncaissement(string reference, string reponseSps, string autorisation);
        bool UpdateFactureEncaissees(string reference);
    }
}
