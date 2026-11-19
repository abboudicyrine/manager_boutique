using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier
{
    public interface IGestionCodeArrondissement
    {
        Task<CodeArrondissementResolutionResult> ResolveByPostalCodeAsync(string codePostal);
        Task SeedIfEmptyAsync();
        Task SynchronizeTestSeedsAsync();
    }
}
