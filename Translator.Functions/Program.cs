using Azure.Monitor.OpenTelemetry.Exporter;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using DotNetEnv;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Translator.Functions.Common;
using Translator.Functions.Common.Auth;
using Translator.Functions.Common.ExternalApis;
using Translator.Functions.Common.Options;
using Translator.Functions.Common.Persistance;
using Translator.Functions.Common.Exceptions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

Env.Load();

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.UseMiddleware<GlobalExceptionMiddleware>();
builder.UseMiddleware<JwtAuthenticationMiddleware>();

builder.Services.AddOptions<StorageOptions>()
	.Configure(opts =>
	{
		opts.ConnectionString = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING") ?? string.Empty;
		opts.AudioBlobContainerName = Environment.GetEnvironmentVariable("AUDIO_BLOB_CONTAINER_NAME") ?? "audio-files";
		opts.TranslationQueueName = Environment.GetEnvironmentVariable("TRANSLATION_QUEUE_NAME") ?? "translation-jobs";
	})
	.ValidateDataAnnotations()
	.ValidateOnStart();

builder.Services.AddOptions<CosmosOptions>()
	.Configure(opts =>
	{
		opts.ConnectionString = Environment.GetEnvironmentVariable("COSMOS_DB_CONNECTION_STRING") ?? string.Empty;
		opts.DatabaseName = Environment.GetEnvironmentVariable("COSMOS_DB_DATABASE_NAME") ?? "TranslatorDb";
		opts.ContainerName = Environment.GetEnvironmentVariable("COSMOS_DB_CONTAINER_NAME") ?? "Translations";
	})
	.ValidateDataAnnotations()
	.ValidateOnStart();

builder.Services.AddOptions<ExternalApiOptions>()
	.Configure(opts =>
	{
		opts.GeminiApiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? string.Empty;
		opts.GeminiModel = Environment.GetEnvironmentVariable("GEMINI_MODEL") ?? "gemini-3.5-flash-lite";
		opts.ElevenLabsApiKey = Environment.GetEnvironmentVariable("ELEVENLABS_API_KEY") ?? string.Empty;
		opts.ElevenLabsVoiceId = Environment.GetEnvironmentVariable("ELEVENLABS_VOICE_ID") ?? "cgSgspJ2msm6clMCkdW9";
	})
	.ValidateDataAnnotations()
	.ValidateOnStart();

builder.Services.AddOptions<AuthOptions>()
	.Configure(opts =>
	{
		opts.Authority = Environment.GetEnvironmentVariable("AUTH_AUTHORITY") ?? string.Empty;
		opts.Audience = Environment.GetEnvironmentVariable("AUTH_AUDIENCE") ?? string.Empty;
	})
	.ValidateDataAnnotations()
	.ValidateOnStart();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
	builder.Services.AddOpenTelemetry()
		.UseFunctionsWorkerDefaults()
		.UseAzureMonitorExporter();
}

builder.Services.AddSingleton(sp =>
{
	var comsosOptions = sp.GetRequiredService<IOptions<CosmosOptions>>().Value;
	var clientOptions = new CosmosClientOptions
	{
		UseSystemTextJsonSerializerWithOptions = JsonDefaults.Options
	};
	return new CosmosClient(comsosOptions.ConnectionString, clientOptions);
});

builder.Services.AddSingleton(sp =>
{
	var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
	return new QueueServiceClient(storageOptions.ConnectionString, new QueueClientOptions
	{
		MessageEncoding = QueueMessageEncoding.Base64
	});
});

builder.Services.AddSingleton<ITranslationStore, CosmosTranslationStore>();

builder.Services.AddHttpClient<GeminiTranslationClient>().AddStandardResilienceHandler();
builder.Services.AddHttpClient<ElevenLabsAudioClient>().AddStandardResilienceHandler();


builder.Services.AddSingleton(sp =>
{
	var storageOptions = sp.GetRequiredService<IOptions<StorageOptions>>().Value;
	return new BlobServiceClient(storageOptions.ConnectionString);
});

builder.Services.AddSingleton<IAudioStorage, AudioBlobStorage>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, JwtCurrentUserService>();

var authAuthority = Environment.GetEnvironmentVariable("AUTH_AUTHORITY") ?? string.Empty;
var authAudience = Environment.GetEnvironmentVariable("AUTH_AUDIENCE") ?? string.Empty;

var cleanAudience = authAudience.Replace("api://", string.Empty, StringComparison.OrdinalIgnoreCase);

builder.Services
	.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.Authority = authAuthority;
		options.MapInboundClaims = false;
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidateAudience = true,
			ValidAudiences = [cleanAudience, $"api://{cleanAudience}"],
			ValidateLifetime = true,
			ValidateIssuerSigningKey = true
		};
	});

builder.Services.AddAuthorization();

builder.Build().Run();
