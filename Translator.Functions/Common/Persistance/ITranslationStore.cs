using Translator.Functions.Features.Translations.Domain;

namespace Translator.Functions.Common.Persistance
{
	public interface ITranslationStore
	{
		Task CreateAsync(TranslationRecord record, CancellationToken ct = default);
		Task<TranslationRecord?> GetByIdAsync(string id, string userId, CancellationToken ct = default);
		Task ReplaceAsync(TranslationRecord record, CancellationToken ct = default);
		Task<IReadOnlyList<TranslationRecord>> ListByUserIdAsync(string userId, CancellationToken ct = default);
	}
}
