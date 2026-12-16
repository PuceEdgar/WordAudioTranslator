using Azure.Storage.Queues;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Translator.Functions.Common;
using Translator.Functions.Common.Auth;
using Translator.Functions.Common.Options;
using Translator.Functions.Common.Persistance;
using Translator.Functions.Features.Translations.Domain;
using Translator.Functions.Features.Translations.ProcessTranslation;

namespace Translator.Functions.Features.Translations.CreateTranslation
{
	public sealed class CreateTranslationEndpoint
	{
		CosmosTranslationStore _cosmosStore;
		QueueServiceClient _queueServiceClient;
		ICurrentUserService _currentUserService;
		IOptions<StorageOptions> _storageOptions;
		ILogger<CreateTranslationEndpoint> _logger;

		public CreateTranslationEndpoint(
			CosmosTranslationStore cosmosStore,
			QueueServiceClient queueServiceClient,
			ICurrentUserService currentUserService,
			IOptions<StorageOptions> storageOptions,
			ILogger<CreateTranslationEndpoint> logger)
		{
			_cosmosStore = cosmosStore;
			_queueServiceClient = queueServiceClient;
			_currentUserService = currentUserService;
			_storageOptions = storageOptions;
			_logger = logger;
		}

		[Function("CreateTranslation")]
		public async Task<IActionResult> Run(
			[HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "translations")]
			HttpRequest req,
			CancellationToken ct)
		{
			CreateTranslationRequest? body;

			try
			{
				body = await JsonSerializer.DeserializeAsync<CreateTranslationRequest>(req.Body, JsonDefaults.Options, cancellationToken: ct);
			}
			catch (JsonException)
			{
				return new BadRequestObjectResult(new { error = "Invalid JSON payload." });
			}


			if (body is null)
			{
				return new BadRequestObjectResult(new { error = "Request body is required." });
			}

			var errors = body.Validate();
			if (errors.Count > 0)
			{
				return new BadRequestObjectResult(new { errors });
			}

			var record = new TranslationRecord 
			{
				UserId = _currentUserService.UserId,
				SourceWord = body.Word.Trim(),
				TargetLanguage = body.TargetLanguage.Trim(),
				Status = TranslationStatus.Pending
			};

			await _cosmosStore.CreateAsync(record, ct);

			var queueClient = _queueServiceClient.GetQueueClient(_storageOptions.Value.TranslationQueueName);
			await queueClient.CreateIfNotExistsAsync(cancellationToken: ct);

			var job = new TranslationJobMessage(record.Id, record.UserId);
			var messageJson = JsonSerializer.Serialize(job, JsonDefaults.Options);
			await queueClient.SendMessageAsync(messageJson, ct);

			_logger.LogInformation("Enqueued translation {TranslationId} for user {UserId}", record.Id, record.UserId);


			req.HttpContext.Response.Headers.Location = $"/api/translations/{record.Id}";
			req.HttpContext.Response.Headers.RetryAfter = "2";

			return new AcceptedResult($"/api/translations/{record.Id}", new CreateTranslationResponse(record.Id, record.Status));
		}

	}
}
