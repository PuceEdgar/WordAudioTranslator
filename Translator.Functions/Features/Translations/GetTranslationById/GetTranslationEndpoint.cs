using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Translator.Functions.Common.Auth;
using Translator.Functions.Common.Persistance;
using Translator.Functions.Features.Translations.Domain;

namespace Translator.Functions.Features.Translations.GetTranslationById
{
	[Authorize]
	public sealed record GetTranslationResponse(
	string Id,
	string SourceWord,
	string TargetLanguage,
	string? TranslatedWord,
	string Status,
	string? ErrorMessage,
	string? AudioDownloadUrl,
	DateTimeOffset CreatedAt);

	public sealed class GetTranslationEndpoint
	{
		ITranslationStore _cosmosStore;
		IAudioStorage _audioBlobStorage;
		ICurrentUserService _currentUserService;

		public GetTranslationEndpoint(ITranslationStore cosmosStore, IAudioStorage audioBlobStorage, ICurrentUserService currentUserService)
		{
			_cosmosStore = cosmosStore;
			_audioBlobStorage = audioBlobStorage;
			_currentUserService = currentUserService;
		}

		[Function("GetTranslationById")]
		public async Task<IActionResult> Run(
			[HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "translations/{id}")] HttpRequest req,
			string id,
			CancellationToken ct)
		{
			var record = await _cosmosStore.GetByIdAsync(id, _currentUserService.UserId, ct);

			if (record is null)
			{
				return new NotFoundObjectResult(new { error = $"Translation '{id}' was not found." });
			}

			string? downloadUrl = record.Status == TranslationStatus.Completed && !string.IsNullOrWhiteSpace(record.BlobPath)
				? _audioBlobStorage.GenerateReadSasUrl(record.BlobPath)
				: null;

			return new OkObjectResult(new GetTranslationResponse(
				record.Id,
				record.SourceWord,
				record.TargetLanguage,
				record.TranslatedWord,
				record.Status,
				record.ErrorMessage,
				downloadUrl,
				record.CreatedAt));
		}
	}
}
