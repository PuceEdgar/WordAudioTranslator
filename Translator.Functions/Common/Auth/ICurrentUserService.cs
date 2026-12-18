using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Translator.Functions.Common.Auth
{
	public interface ICurrentUserService
	{
		string? UserId { get; }
	}

	public sealed class JwtCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
	{
		public string UserId
		{
			get
			{
				var user = httpContextAccessor.HttpContext?.User;
				var userId = user?.FindFirstValue("sub")
							 ?? user?.FindFirstValue(ClaimTypes.NameIdentifier)
							 ?? user?.FindFirstValue("oid");

				if (string.IsNullOrWhiteSpace(userId))
					throw new UnauthorizedAccessException("Authenticated user ID claim is missing.");

				return userId;
			}
		}
	}
}
