using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;
using System.Net;
using Translator.Functions.Common.Options;
using Translator.Functions.Features.Translations.Domain;

namespace Translator.Functions.Common.Persistance
{
	public sealed class CosmosTranslationStore : ITranslationStore
	{
		private readonly Container _container;

		public CosmosTranslationStore(CosmosClient cosmosClient, IOptions<CosmosOptions> options)
		{
			_container = cosmosClient.GetContainer(options.Value.DatabaseName, options.Value.ContainerName);
		}

		public async Task CreateAsync(TranslationRecord record, CancellationToken ct = default)
		{
			await _container.CreateItemAsync(record, new PartitionKey(record.UserId), cancellationToken: ct);
		}

		public async Task<TranslationRecord?> GetByIdAsync(string id, string userId, CancellationToken ct = default)
		{
			try
			{
				var response = await _container.ReadItemAsync<TranslationRecord>(id, new PartitionKey(userId), cancellationToken: ct);
				return response.Resource;
			}
			catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
			{
				return null;
			}
		}

		public async Task ReplaceAsync(TranslationRecord record, CancellationToken ct = default)
		{
			await _container.ReplaceItemAsync(record, record.Id, new PartitionKey(record.UserId), cancellationToken: ct);
		}

		public async Task<IReadOnlyList<TranslationRecord>> ListByUserIdAsync(string userId, CancellationToken ct = default)
		{
			var query = new QueryDefinition("SELECT * FROM c WHERE c.userId = @userId ORDER BY c.createdAt DESC")
				.WithParameter("@userId", userId);

			var results = new List<TranslationRecord>();

			using var iterator = _container.GetItemQueryIterator<TranslationRecord>(query, requestOptions: new QueryRequestOptions { PartitionKey = new PartitionKey(userId) });

			while (iterator.HasMoreResults)
			{
				var response = await iterator.ReadNextAsync(ct);
				results.AddRange(response.Resource);
			}

			return results;
		}

	}
}
