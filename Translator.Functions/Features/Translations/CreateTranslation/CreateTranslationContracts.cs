namespace Translator.Functions.Features.Translations.CreateTranslation
{
	public sealed record CreateTranslationRequest(string Word, string TargetLanguage)
	{
		public List<string> Validate()
		{
			var errors = new List<string>();

			if (string.IsNullOrWhiteSpace(Word))
			{
				errors.Add("Word is required.");
			}
			else if (Word.Trim().Length > 100)
			{
				errors.Add("Word must not exceed 100 characters.");
			}


			if (string.IsNullOrWhiteSpace(TargetLanguage))
			{
				errors.Add("TargetLanguage is required.");
			}
			else if (TargetLanguage.Trim().Length > 40)
			{
				errors.Add("TargetLanguage must be 40 characters or fewer.");
			}
			return errors;
		}
	}

	public sealed record CreateTranslationResponse(string Id, string Status);
}
