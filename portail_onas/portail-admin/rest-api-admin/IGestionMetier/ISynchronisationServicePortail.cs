using System.Collections.Generic;
using System.Threading.Tasks;
using ObjetMetier;
using ObjetMetier.Synchronisation;

namespace IGestionMetier
{
    public interface ISynchronisationServicePortail
    {
        Task<SynchronisationRunResult> RunModuleAsync(string nomObjet, Administrateur administrateur, string userLogin = null);
        Task<IReadOnlyList<SynchronisationRunResult>> RunModulesAsync(IEnumerable<string> modules, Administrateur administrateur, string userLogin = null);
        Task<IReadOnlyList<SynchronisationRunResult>> RunAllAsync(Administrateur administrateur);
    }
}
