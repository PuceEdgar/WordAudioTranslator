using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using System.Net;
using System.Text;
using System.Text.Json;
using Translator.Functions.Common;
using Translator.Functions.Common.ExternalApis;
using Translator.Functions.Common.Options;
using Translator.Functions.Common.Persistance;
using Translator.Functions.Features.Translations.Domain;
using Translator.Functions.Features.Translations.ProcessTranslation;
using Translator.Functions.Tests.Helpers;

namespace Translator.Functions.Tests.Features
{
	public sealed class ProcessTranslationWorkerTests
	{
		[Fact]
		public async Task Run_WhenRecordAlreadyCompleted_SkipsExternalApisAndBlobUpload()
		{
			var store = Substitute.For<ITranslationStore>();
			var storage = Substitute.For<IAudioStorage>();

			var existing = new TranslationRecord
			{
				Id = "tx-1",
				UserId = "user-1",
				SourceWord = "test",
				TargetLanguage = "Latvian",
				Status = TranslationStatus.Completed
			};

			store.GetByIdAsync("tx-1", "user-1", Arg.Any<CancellationToken>())
				.Returns(existing);

			var unusedHandler = new FakeHttpMessageHandler(_ => throw new InvalidOperationException("External API should not be called!"));

			var apiOptions = Options.Create(new ExternalApiOptions { GeminiApiKey = "test-key" , ElevenLabsApiKey = "sk_test-key" });
			var gemini = new GeminiTranslationClient(new HttpClient(unusedHandler), apiOptions);
			var elevenLabs = new ElevenLabsAudioClient(new HttpClient(unusedHandler), apiOptions);

			var worker = new ProcessTranslationWorker(store, gemini, elevenLabs, storage, NullLogger<ProcessTranslationWorker>.Instance);

			var msg = JsonSerializer.Serialize(new TranslationJobMessage("tx-1", "user-1"), JsonDefaults.Options);

			await worker.Run(msg, CancellationToken.None);

			await storage.DidNotReceiveWithAnyArgs().UploadAudioAsync(default!, default!, default!, TestContext.Current.CancellationToken);
			await store.DidNotReceiveWithAnyArgs().ReplaceAsync(default!, TestContext.Current.CancellationToken);
		}

		[Fact]
		public async Task Run_ValidPendingRecord_TranslatesGeneratesAudioUploadsAndMarksCompleted()
		{
			var store = Substitute.For<ITranslationStore>();
			var storage = Substitute.For<IAudioStorage>();

			var pending = new TranslationRecord
			{
				Id = "tx-2",
				UserId = "user-1",
				SourceWord = "test",
				TargetLanguage = "Latvian",
				Status = TranslationStatus.Pending
			};

			store.GetByIdAsync("tx-2", "user-1", Arg.Any<CancellationToken>()).Returns(pending);
			storage.UploadAudioAsync("user-1", "tx-2", Arg.Any<Stream>(), Arg.Any<CancellationToken>())
				.Returns("user-1/tx-2.mp3");

			var geminiHandler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new StringContent(
					"""{"candidates":[{"content":{"parts":[{"text":"{\"translatedWord\":\"tests\",\"languageCode\":\"lv\"}"}]}}]}""",
					Encoding.UTF8,
					"application/json")
			});

			var elevenHandler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
			{
				Content = new ByteArrayContent([0x01, 0x02, 0x03])
			});

			var apiOpts = Options.Create(new ExternalApiOptions { GeminiApiKey = "k", ElevenLabsApiKey = "sk_k" });
			var worker = new ProcessTranslationWorker(
				store,
				new GeminiTranslationClient(new HttpClient(geminiHandler), apiOpts),
				new ElevenLabsAudioClient(new HttpClient(elevenHandler), apiOpts),
				storage,
				NullLogger<ProcessTranslationWorker>.Instance);

			var msg = JsonSerializer.Serialize(new TranslationJobMessage("tx-2", "user-1"), JsonDefaults.Options);

			await worker.Run(msg, CancellationToken.None);

			Assert.Equal(TranslationStatus.Completed, pending.Status);
			Assert.Equal("tests", pending.TranslatedWord);
			Assert.Equal("user-1/tx-2.mp3", pending.BlobPath);
			await storage.Received(1).UploadAudioAsync("user-1", "tx-2", Arg.Any<Stream>(), Arg.Any<CancellationToken>());
		}
		
	}
}
