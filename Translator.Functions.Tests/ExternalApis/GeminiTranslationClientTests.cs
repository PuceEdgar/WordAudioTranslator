using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using Translator.Functions.Common.ExternalApis;
using Translator.Functions.Common.Options;
using Translator.Functions.Tests.Helpers;

namespace Translator.Functions.Tests.ExternalApis
{
    public sealed class GeminiTranslationClientTests
    {
        [Fact]
        public async Task TranslateWordAsync_ParsesStructuredJson_AndNormalizesCode()
        {
            var fakeGeminiResponse = """
            {
              "candidates": [
                {
                  "content": {
                    "parts": [
                      { "text": "{\"translatedWord\": \"  tests  \", \"languageCode\": \" LV \"}" }
                    ]
                  }
                }
              ]
            }
            """;

            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(fakeGeminiResponse, Encoding.UTF8, "application/json")
            });

            var options = Options.Create(new ExternalApiOptions
            {
                GeminiApiKey = "fake-api-key",
                GeminiModel = "fake-model"
            });

            var client = new GeminiTranslationClient(new HttpClient(handler), options);

            var result = await client.TranslateWordAsync("test", "latvian", CancellationToken.None);

            Assert.Equal("tests", result.TranslatedWord);
            Assert.Equal("lv", result.LanguageCode);
        }

        [Fact]
        public async Task TranslateWordAsync_WhenApiFails_ThrowsHttpRequestExceptionWithBody()
        {
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("Invalid model name", Encoding.UTF8, "text/plain")
            });

            var options = Options.Create(new ExternalApiOptions
            {
                GeminiApiKey = "fake-api-key"
            });
            var client = new GeminiTranslationClient(new HttpClient(handler), options);

            var exception = await Assert.ThrowsAsync<HttpRequestException>(() => client.TranslateWordAsync("test", "latvian", CancellationToken.None));

            Assert.Contains("Invalid model name", exception.Message);
		}
    }
}
