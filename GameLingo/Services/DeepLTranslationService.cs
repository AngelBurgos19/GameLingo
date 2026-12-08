
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GameLingo.Interfaces;

namespace GameLingo.Services
{
    public sealed class DeepLTranslationService
        : ITranslationService
    {
        private static readonly HttpClient _client = new()
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        private readonly string _apiKey;
        private readonly string _endpoint;

        public DeepLTranslationService(
            string apiKey,
            bool useFreeApi = true)
        {
            _apiKey = apiKey;

            _endpoint = useFreeApi
                ? "https://api-free.deepl.com/v2/translate"
                : "https://api.deepl.com/v2/translate";
        }

        public async Task<string> TranslateAsync(
            string text,
            string sourceLanguage = "ja",
            string targetLanguage = "es",
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            string target = targetLanguage.ToUpperInvariant();

            if (target == "EN")
                target = "EN-US";

            var body = new
            {
                text = new[] { text },
                source_lang = sourceLanguage.ToUpperInvariant(),
                target_lang = target
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                _endpoint
            );

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "DeepL-Auth-Key",
                    _apiKey
                );

            request.Content = JsonContent.Create(body);

            using var response = await _client.SendAsync(
                request,
                cancellationToken
            );

            response.EnsureSuccessStatusCode();

            string json = await response.Content
                .ReadAsStringAsync(cancellationToken);

            using var document = JsonDocument.Parse(json);

            return document.RootElement
                .GetProperty("translations")[0]
                .GetProperty("text")
                .GetString() ?? string.Empty;
        }
    }
}
