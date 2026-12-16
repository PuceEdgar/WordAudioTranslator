using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using Translator.Functions.Common.Options;

namespace Translator.Functions.Common.ExternalApis
{
	public sealed class ElevenLabsAudioClient
	{
		HttpClient _httpClient;
		IOptions<ExternalApiOptions> _externalApiOptions;

		public ElevenLabsAudioClient(HttpClient httpClient, IOptions<ExternalApiOptions> externalApiOptions)
		{
			_httpClient = httpClient;
			_externalApiOptions = externalApiOptions;
		}

		//TODO: Later pass target language code to ElevenLabs API for TTS for better results..
		public async Task<MemoryStream> SynthesizeSpeechAsync(string text, string languageCode, CancellationToken ct = default)
		{
			var cfg = _externalApiOptions.Value;
			var url = $"https://api.elevenlabs.io/v1/text-to-speech/{cfg.ElevenLabsVoiceId}?output_format=mp3_44100_64";

			using var request = new HttpRequestMessage(HttpMethod.Post, url);			
			request.Headers.Add("xi-api-key", cfg.ElevenLabsApiKey);
			request.Headers.Add("Accept", "audio/mpeg");

			request.Content = JsonContent.Create(new
			{
				text,
				model_id = "eleven_v4_turbo",
				voice_settings = new
				{
					stability = 0.5,
					similarity_boost = 0.75
				},
				language_code = languageCode
			});

			using var response = await _httpClient.SendAsync(
			request,
			HttpCompletionOption.ResponseHeadersRead,
			ct);

			if (!response.IsSuccessStatusCode)
			{
				var errorBody = await response.Content.ReadAsStringAsync(ct);
				throw new HttpRequestException(
					$"ElevenLabs API failed ({(int)response.StatusCode}): {errorBody}",
					null,
					response.StatusCode);
			}

			var audioStream = new MemoryStream();
			await response.Content.CopyToAsync(audioStream, ct);
			audioStream.Position = 0;

			return audioStream;
		}
	}
}
