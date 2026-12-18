using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;
using Translator.Functions.Common.Options;

namespace Translator.Functions.Common.Persistance
{
	public sealed class AudioBlobStorage : IAudioStorage
	{
		BlobServiceClient _blobServiceClient;
		IOptions<StorageOptions> _storageOptions;

		public AudioBlobStorage(BlobServiceClient blobServiceClient, IOptions<StorageOptions> storageOptions)
		{
			_blobServiceClient = blobServiceClient;
			_storageOptions = storageOptions;
		}

		public async Task<string> UploadAudioAsync(string userId, string translationId, Stream audioStream, CancellationToken ct = default)
		{
			var containerClient = _blobServiceClient.GetBlobContainerClient(_storageOptions.Value.AudioBlobContainerName);

			await containerClient.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);

			var blobPath = $"{userId}/{translationId}.mp3";
			var blobClient = containerClient.GetBlobClient(blobPath);

			await blobClient.UploadAsync(
				audioStream, 
				new BlobUploadOptions 
				{ 
					HttpHeaders = new BlobHttpHeaders { ContentType = "audio/mp3" } 
				}, 
				cancellationToken: ct);

			return blobPath;
		}

		public string GenerateReadSasUrl(string blobPath, TimeSpan? validFor = null)
		{
			var containerClient = _blobServiceClient.GetBlobContainerClient(_storageOptions.Value.AudioBlobContainerName);

			var blobClient = containerClient.GetBlobClient(blobPath);

			if (!blobClient.CanGenerateSasUri)
			{
				throw new InvalidOperationException("BlobClient cannot generate SAS URI. Ensure that the BlobServiceClient is created with the appropriate credentials.");
			}

			var sasBuilder = new BlobSasBuilder
			{
				BlobContainerName = containerClient.Name,
				BlobName = blobPath,
				Resource = "b",
				StartsOn = DateTimeOffset.UtcNow.AddMinutes(-2),
				ExpiresOn = DateTimeOffset.UtcNow.Add(validFor ?? TimeSpan.FromMinutes(15))
			};

			sasBuilder.SetPermissions(BlobSasPermissions.Read);

			return blobClient.GenerateSasUri(sasBuilder).ToString();
		}
	}
}
