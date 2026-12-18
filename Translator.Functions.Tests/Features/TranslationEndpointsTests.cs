using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using Translator.Functions.Common.Auth;
using Translator.Functions.Common.Persistance;
using Translator.Functions.Features.Translations.Domain;
using Translator.Functions.Features.Translations.GetTranslationById;
using Translator.Functions.Features.Translations.ListTranslations;

namespace Translator.Functions.Tests.Features
{
	public sealed class TranslationEndpointsTests
	{
		[Fact]
		public async Task GetById_WhenCompletedForCurrentUser_ReturnsOkWithSasDownloadUrl()
		{
			var store = Substitute.For<ITranslationStore>();
			var storage = Substitute.For<IAudioStorage>();
			var user = Substitute.For<ICurrentUserService>();
			user.UserId.Returns("user-a");

			var record = new TranslationRecord
			{
				Id = "tx-100",
				UserId = "user-a",
				SourceWord = "hello",
				TargetLanguage = "Latvian",
				TranslatedWord = "sveiki",
				BlobPath = "user-a/tx-100.mp3",
				Status = TranslationStatus.Completed
			};

			store.GetByIdAsync("tx-100", "user-a", Arg.Any<CancellationToken>()).Returns(record);
			storage.GenerateReadSasUrl("user-a/tx-100.mp3").Returns("https://blob.test");

			var endpoint = new GetTranslationEndpoint(store, storage, user);
			var result = await endpoint.Run(new DefaultHttpContext().Request, "tx-100", CancellationToken.None);

			var ok = Assert.IsType<OkObjectResult>(result);
			var dto = Assert.IsType<GetTranslationResponse>(ok.Value);
			Assert.Equal("https://blob.test", dto.AudioDownloadUrl);
		}

		[Fact]
		public async Task GetById_WhenStillPending_ReturnsOkWithNullDownloadUrl()
		{
			var store = Substitute.For<ITranslationStore>();
			var storage = Substitute.For<IAudioStorage>();
			var user = Substitute.For<ICurrentUserService>();
			user.UserId.Returns("user-a");

			var pending = new TranslationRecord
			{
				Id = "tx-101",
				UserId = "user-a",
				SourceWord = "hello",
				TargetLanguage = "Latvian",
				Status = TranslationStatus.Pending
			};

			store.GetByIdAsync("tx-101", "user-a", Arg.Any<CancellationToken>()).Returns(pending);

			var endpoint = new GetTranslationEndpoint(store, storage, user);
			var result = await endpoint.Run(new DefaultHttpContext().Request, "tx-101", CancellationToken.None);

			var ok = Assert.IsType<OkObjectResult>(result);
			var dto = Assert.IsType<GetTranslationResponse>(ok.Value);
			Assert.Null(dto.AudioDownloadUrl);
			storage.DidNotReceiveWithAnyArgs().GenerateReadSasUrl(default!);
		}

		[Fact]
		public async Task GetById_WhenRecordBelongsToDifferentUser_ReturnsNotFound()
		{
			var store = Substitute.For<ITranslationStore>();
			var storage = Substitute.For<IAudioStorage>();
			var user = Substitute.For<ICurrentUserService>();
			user.UserId.Returns("user-b");

			store.GetByIdAsync("tx-100", "user-b", Arg.Any<CancellationToken>())
				.Returns((TranslationRecord?)null);

			var endpoint = new GetTranslationEndpoint(store, storage, user);
			var result = await endpoint.Run(new DefaultHttpContext().Request, "tx-100", CancellationToken.None);

			Assert.IsType<NotFoundObjectResult>(result);
		}

		[Fact]
		public async Task ListTranslations_ReturnsOnlyCompletedSasUrls_ForCurrentUser()
		{
			var store = Substitute.For<ITranslationStore>();
			var storage = Substitute.For<IAudioStorage>();
			var user = Substitute.For<ICurrentUserService>();
			user.UserId.Returns("user-a");

			var records = new List<TranslationRecord>
		{
			new()
			{
				Id = "tx-1",
				UserId = "user-a",
				SourceWord = "one",
				TargetLanguage = "Latvian",
				TranslatedWord = "viens",
				BlobPath = "user-a/tx-1.mp3",
				Status = TranslationStatus.Completed
			},
			new()
			{
				Id = "tx-2",
				UserId = "user-a",
				SourceWord = "two",
				TargetLanguage = "Latvian",
				Status = TranslationStatus.Processing
			}
		};

			store.ListByUserIdAsync("user-a", Arg.Any<CancellationToken>()).Returns(records);
			storage.GenerateReadSasUrl("user-a/tx-1.mp3").Returns("https://blob.test");

			var endpoint = new ListTranslationsEndpoint(store, storage, user);
			var result = await endpoint.Run(new DefaultHttpContext().Request, CancellationToken.None);

			var ok = Assert.IsType<OkObjectResult>(result);
			var items = Assert.IsAssignableFrom<IReadOnlyList<TranslationHistoryItem>>(ok.Value);
			Assert.Equal(2, items.Count);
			Assert.Equal("https://blob.test", items[0].AudioDownloadUrl);
			Assert.Null(items[1].AudioDownloadUrl);
		}
	}
}
