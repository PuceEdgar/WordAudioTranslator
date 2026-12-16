using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Translator.Functions.Common.Options;

namespace Translator.Functions.Common.ExternalApis
{
	public sealed record TranslationResult(string TranslatedWord, string LanguageCode);
	public sealed class GeminiTranslationClient
	{
		HttpClient _httpClient;
		IOptions<ExternalApiOptions> _externalApiOptions;

		public GeminiTranslationClient(HttpClient httpClient, IOptions<ExternalApiOptions> externalApiOptions)
		{
			_httpClient = httpClient;
			_externalApiOptions = externalApiOptions;
		}

		public async Task<TranslationResult> TranslateWordAsync(string sourceWord, string targetLanguage, CancellationToken ct = default)
		{
			var cfg = _externalApiOptions.Value;
			var url = $"https://generativelanguage.googleapis.com/v1beta/models/{cfg.GeminiModel}:generateContent";

			var payload = new
			{
				systemInstruction = new 
				{
					parts = new[]
					{
						new 
						{
							text = "You are a precise dictionary translator. Translate the user's word into the requested target language and provide the lowercase 2-letter ISO 639-1 language code for that target language (e.g., 'lv' for Latvian, 'en' for English, 'ko' for Korean). Return only the translated word or short equivalent phrase with no quotes, explanations, or extra punctuation."
						}
					}
				},
				contents = new[]
				{
					new
					{
						parts = new[]
						{
							new { text = $"Translate '{sourceWord}' into {targetLanguage}." }
						}
					}
				},
				generationConfig = new
				{
					temperature = 0.1,
					responseMimeType = "application/json",
					responseSchema = new
					{
						type = "OBJECT",
						properties = new
						{
							translatedWord = new { type = "STRING" },
							languageCode = new { type = "STRING" }
						},
						required = new[] { "translatedWord", "languageCode" }
					}
				}
			};

			using var request = new HttpRequestMessage(HttpMethod.Post, url);
			request.Headers.Add("x-goog-api-key", cfg.GeminiApiKey);
			request.Content = JsonContent.Create(payload);

			using var response = await _httpClient.SendAsync(request, ct);

			if (!response.IsSuccessStatusCode)
			{
				var errorBody = await response.Content.ReadAsStringAsync(ct);
				throw new HttpRequestException(
					$"Gemini API failed ({(int)response.StatusCode}): {errorBody}",
					null,
					response.StatusCode);
			}

			using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);

			var jsonText = doc.RootElement
				.GetProperty("candidates")[0]
				.GetProperty("content")
				.GetProperty("parts")[0]
				.GetProperty("text")
				.GetString();

			if (string.IsNullOrWhiteSpace(jsonText))
			{
				throw new InvalidOperationException("Gemini returned an empty response.");
			}

			var result = JsonSerializer.Deserialize<TranslationResult>(jsonText, JsonDefaults.Options)
				?? throw new InvalidOperationException("Failed to deserialize Gemini translation JSON.");

			return new TranslationResult(
			result.TranslatedWord.Trim(),
			result.LanguageCode.Trim().ToLowerInvariant());
		}
	}
}
