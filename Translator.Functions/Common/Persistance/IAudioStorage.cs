namespace Translator.Functions.Common.Persistance
{
	public interface IAudioStorage
	{
		Task<string> UploadAudioAsync(string userId, string translationId, Stream audioStream, CancellationToken ct = default);
		string GenerateReadSasUrl(string blobPath, TimeSpan? validFor = null);
	}
}
