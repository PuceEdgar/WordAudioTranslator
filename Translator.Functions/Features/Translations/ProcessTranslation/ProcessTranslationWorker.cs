using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Translator.Functions.Common;
using Translator.Functions.Common.ExternalApis;
using Translator.Functions.Common.Persistance;
using Translator.Functions.Features.Translations.Domain;

namespace Translator.Functions.Features.Translations.ProcessTranslation
{
	public sealed class ProcessTranslationWorker
	{
		CosmosTranslationStore _cosmosStore;
		GeminiTranslationClient _geminiClient;
		ElevenLabsAudioClient _elevenLabsClient;
		AudioBlobStorage _audioBlobStorage;
		ILogger<ProcessTranslationWorker> _logger;

		public ProcessTranslationWorker(
			CosmosTranslationStore cosmosStore,
			GeminiTranslationClient geminiClient,
			ElevenLabsAudioClient elevenLabsClient,
			AudioBlobStorage audioBlobStorage,
			ILogger<ProcessTranslationWorker> logger)
		{
			_cosmosStore = cosmosStore;
			_geminiClient = geminiClient;
			_elevenLabsClient = elevenLabsClient;
			_audioBlobStorage = audioBlobStorage;
			_logger = logger;
		}

		[Function("ProcessTranslation")]
		public async Task Run([QueueTrigger("translation-jobs")] string messageBody,
		CancellationToken ct)
		{
			var job = JsonSerializer.Deserialize<TranslationJobMessage>(messageBody, JsonDefaults.Options)
			?? throw new InvalidOperationException("Failed to deserialize TranslationJobMessage.");

			using var scope = _logger.BeginScope(new Dictionary<string, object>
			{
				["TranslationId"] = job.TranslationId,
				["UserId"] = job.UserId
			});

			var record = await _cosmosStore.GetByIdAsync(job.TranslationId, job.UserId, ct);

			if (record is null)
			{
				_logger.LogWarning("Translation record not found for TranslationId: {TranslationId}, UserId: {UserId}", job.TranslationId, job.UserId);
				return;
			}

			if (record.Status == TranslationStatus.Completed)
			{
				_logger.LogInformation("Translation already completed; skipping duplicate execution.");
				return;
			}

			try
			{
				record.Status = TranslationStatus.Processing;
				await _cosmosStore.ReplaceAsync(record, ct);

				_logger.LogInformation("Translating '{Word}' into {TargetLanguage}", record.SourceWord, record.TargetLanguage);
				var translation = await _geminiClient.TranslateWordAsync(record.SourceWord, record.TargetLanguage, ct);

				_logger.LogInformation("Generating audio for '{TranslatedWord}' ({LanguageCode})", translation.TranslatedWord, translation.LanguageCode);

				await using var audioStream = await _elevenLabsClient.SynthesizeSpeechAsync(translation.TranslatedWord, translation.LanguageCode, ct: ct);

				var blobPath = await _audioBlobStorage.UploadAudioAsync(record.UserId, record.Id, audioStream, ct);

				record.TranslatedWord = translation.TranslatedWord;
				record.BlobPath = blobPath;
				record.Status = TranslationStatus.Completed;
				record.TargetLanguageCode = translation.LanguageCode;
				record.ErrorMessage = null;
				await _cosmosStore.ReplaceAsync(record, ct);

				_logger.LogInformation("Successfully completed translation and uploaded audio to {BlobPath}", blobPath);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error processing translation for TranslationId: {TranslationId}, UserId: {UserId}", job.TranslationId, job.UserId);

				record.Status = TranslationStatus.Failed;
				record.ErrorMessage = ex.Message;
				await _cosmosStore.ReplaceAsync(record, ct);

				throw;
			}
		}
	}
}
