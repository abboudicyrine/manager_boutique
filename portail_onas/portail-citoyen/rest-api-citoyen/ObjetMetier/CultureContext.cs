using System.Threading;

namespace ObjetMetier
{
    public static class CultureContext
    {
        private static readonly AsyncLocal<string> _currentLanguage = new AsyncLocal<string>();

        public static string CurrentLanguage
        {
            get => _currentLanguage.Value ?? "fr";
            set => _currentLanguage.Value = value;
        }
    }
}
