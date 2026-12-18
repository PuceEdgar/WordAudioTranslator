using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Translator.Functions.Common.Options
{
	public sealed class StorageOptions
	{
		public const string SectionName = "Storage";

		[Required]
		public string ConnectionString { get; set; } = string.Empty;

		[Required]
		public string AudioBlobContainerName { get; set; } = "audio-files";

		[Required]
		public string TranslationQueueName { get; set; } = "translation-jobs";
	}

	public sealed class CosmosOptions
	{
		public const string SectionName = "Cosmos";

		[Required]
		public string ConnectionString { get; set; } = string.Empty;

		[Required]
		public string DatabaseName { get; set; } = "TranslatorDb";

		[Required]
		public string ContainerName { get; set; } = "Translations";
	}

	public sealed class  ExternalApiOptions
	{
		public const string SectionName = "ExternalApis";

		[Required]
		public string GeminiApiKey { get; set; } = string.Empty;

		[Required]
		public string GeminiModel { get; set; } = "gemini-3.5-flash";

		[Required]
		public string ElevenLabsApiKey { get; set; } = string.Empty;

		[Required]
		public string ElevenLabsVoiceId { get; set; } = "cgSgspJ2msm6clMCkdW9";
	}

	public sealed class AuthOptions
	{
		public const string SectionName = "Auth";

		[Required]
		public string Authority { get; set; } = string.Empty;

		[Required]
		public string Audience { get; set; } = string.Empty;
	}
}
