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
	public sealed class GeminiTranslationClient
	{
		HttpClient _httpClient;
		IOptions<ExternalApiOptions> _externalApiOptions;

		public GeminiTranslationClient(HttpClient httpClient, IOptions<ExternalApiOptions> externalApiOptions)
		{
			_httpClient = httpClient;
			_externalApiOptions = externalApiOptions;
		}

		public async Task<string> TranslateWordAsync(string sourceWord, string targetLanguage, CancellationToken ct = default)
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
							text = "You are a precise dictionary translator. Translate the user's word into the requested target language. Return ONLY the translated word or short equivalent phrase—no quotes, no explanations, no pronunciation guides, and no extra punctuation."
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
					temperature = 0.1
				}
			};

			using var request = new HttpRequestMessage(HttpMethod.Post, url);
			request.Headers.Add("x-goog-api-key", cfg.GeminiApiKey);
			request.Content = JsonContent.Create(payload);

			using var response = await _httpClient.SendAsync(request, ct);
			response.EnsureSuccessStatusCode();

			using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);

			var translated = doc.RootElement
				.GetProperty("candidates")[0]
				.GetProperty("content")
				.GetProperty("parts")[0]
				.GetProperty("text")
				.GetString();

			if (string.IsNullOrWhiteSpace(translated))
			{
				throw new InvalidOperationException("Gemini returned an empty translation");
			}

			return translated.Trim();
		}
	}
}
