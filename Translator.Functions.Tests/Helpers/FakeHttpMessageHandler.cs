namespace Translator.Functions.Tests.Helpers
{
	public sealed class FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
	{
		public HttpRequestMessage? LastRequest { get; private set; }
		public string? LastRequestBody { get; private set; }
		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			LastRequest = request;
			if (request.Content is not null)
			{
				LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
			}
			return handler(request);
		}
	}
}
