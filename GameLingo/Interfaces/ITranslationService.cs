using System.Threading;
using System.Threading.Tasks;

namespace GameLingo.Interfaces
{
    public interface ITranslationService
    {
        Task<string> TranslateAsync(
            string text,
            string sourceLanguage = "ja",
            string targetLanguage = "es",
            CancellationToken cancellationToken = default
        );
    }
}