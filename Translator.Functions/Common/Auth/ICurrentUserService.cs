namespace Translator.Functions.Common.Auth
{
	public interface ICurrentUserService
	{
		string? UserId { get; }
	}

	public sealed class StubCurrentUserService : ICurrentUserService
	{
		public string? UserId => "stub-user-id";
	}
}
