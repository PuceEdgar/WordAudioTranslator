using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Translator.Functions.Common.Auth;
using Translator.Functions.Common.Persistance;
using Translator.Functions.Features.Translations.Domain;

namespace Translator.Functions.Features.Translations.ListTranslations
{
	[Authorize]
	public sealed record TranslationHistoryItem(
	string Id,
	string SourceWord,
	string TargetLanguage,
	string? TranslatedWord,
	string Status,
	string? AudioDownloadUrl,
	DateTimeOffset CreatedAt);

	public sealed class ListTranslationsEndpoint
	{
		ITranslationStore _cosmosStore;
		IAudioStorage _audioBlobStorage;
		ICurrentUserService _currentUserService;

		public ListTranslationsEndpoint(ITranslationStore cosmosStore, IAudioStorage audioBlobStorage, ICurrentUserService currentUserService)
		{
			_cosmosStore = cosmosStore;
			_audioBlobStorage = audioBlobStorage;
			_currentUserService = currentUserService;
		}

		[Function("ListTranslations")]
		public async Task<IActionResult> Run(
			[HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "translations")] HttpRequest req,
			CancellationToken ct)
		{
			var records = await _cosmosStore.ListByUserIdAsync(_currentUserService.UserId, ct);

			var items = records.Select( r => new TranslationHistoryItem(
				r.Id,
				r.SourceWord,
				r.TargetLanguage,
				r.TranslatedWord,
				r.Status,
				r.Status == TranslationStatus.Completed && !string.IsNullOrWhiteSpace(r.BlobPath)
					? _audioBlobStorage.GenerateReadSasUrl(r.BlobPath)
					: null,
				r.CreatedAt
				)).ToList();

			return new OkObjectResult(items);
		}
	}
}
