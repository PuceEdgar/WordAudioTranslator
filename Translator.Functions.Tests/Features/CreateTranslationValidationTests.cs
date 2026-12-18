using Translator.Functions.Features.Translations.CreateTranslation;

namespace Translator.Functions.Tests.Features
{
	public sealed class CreateTranslationValidationTests
	{
		[Fact]
		public void Validate_WithValidInput_ReturnsNoErrors()
		{
			// Arrange
			var request = new CreateTranslationRequest("Hello", "latvian");
			
			// Act
			var errors = request.Validate();
			// Assert
			Assert.Empty(errors);
		}

		[Theory]
		[InlineData("", "english")]
		[InlineData("   ", "latvian")]
		[InlineData("Hello", "")]
		[InlineData(" ", " ")]
		public void Validate_WithMissingFields_ReturnsValidationError(string word, string targetLanguage)
		{
			// Arrange
			var request = new CreateTranslationRequest(word, targetLanguage);

			// Act
			var errors = request.Validate();

			// Assert
			Assert.NotEmpty(errors);
		}

		[Fact]
		public void Validate_WhenWordExceedsMaxLength_ReturnsValidationError()
		{
			// Arrange
			var longWord = new string('a', 101);
			var request = new CreateTranslationRequest(longWord, "spanish");
			// Act
			var errors = request.Validate();
			// Assert
			Assert.Contains(errors, e => e.Contains("100"));
		}

		[Fact]
		public void Validate_WhenTargetLanguageExceedsMaxLength_ReturnsValidationError()
		{
			// Arrange
			var longTargetLanguage = new string('b', 41);
			var request = new CreateTranslationRequest("Hello", longTargetLanguage);
			// Act
			var errors = request.Validate();
			// Assert
			Assert.Contains(errors, e => e.Contains("40"));
		}
	}
}
