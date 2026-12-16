namespace Translator.Functions.Features.Translations.Domain
{
	public sealed class TranslationRecord
	{
		public string Id { get; init; } = Guid.NewGuid().ToString("N");
		public string UserId { get; init; } = string.Empty;
		public string SourceWord { get; init; } = string.Empty;
		public string TargetLanguage { get; init; } = string.Empty;
		public string TargetLanguageCode { get; set; } = string.Empty;
		public string? TranslatedWord { get; set; }
		public string? BlobPath { get; set; }
		public string Status { get; set; } = TranslationStatus.Pending;
		public string? ErrorMessage { get; set; }
		public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
	}

	public static class TranslationStatus
	{
		public const string Pending = "Pending";
		public const string Processing = "Processing";
		public const string Completed = "Completed";
		public const string Failed = "Failed";
	}

}
