using Microsoft.AspNetCore.Http;
using NSubstitute;
using System.Security.Claims;
using Translator.Functions.Common.Auth;

namespace Translator.Functions.Tests.Auth
{
	public sealed class JwtCurrentUserServiceTests
	{
		[Fact]
		public void UserId_WithSubClaim_ReturnsSubjectId()
		{
			var context = new DefaultHttpContext
			{
				User = new ClaimsPrincipal(new ClaimsIdentity(
					[new Claim("sub", "entra-sub-123"), new Claim("oid", "entra-oid-456")], "Bearer"))
			};

			var accessor = Substitute.For<IHttpContextAccessor>();
			accessor.HttpContext.Returns(context);

			var service = new JwtCurrentUserService(accessor);

			Assert.Equal("entra-sub-123", service.UserId);
		}

		[Fact]
		public void UserId_WithOnlyOidClaim_FallsBackToObjectId()
		{
			var context = new DefaultHttpContext
			{
				User = new ClaimsPrincipal(new ClaimsIdentity(
					[new Claim("oid", "entra-oid-456")], "Bearer"))
			};

			var accessor = Substitute.For<IHttpContextAccessor>();
			accessor.HttpContext.Returns(context);

			var service = new JwtCurrentUserService(accessor);

			Assert.Equal("entra-oid-456", service.UserId);
		}

		[Fact]
		public void UserId_WhenNoUserClaimsPresent_ThrowsUnauthorizedAccessException()
		{
			var accessor = Substitute.For<IHttpContextAccessor>();
			accessor.HttpContext.Returns(new DefaultHttpContext());

			var service = new JwtCurrentUserService(accessor);

			Assert.Throws<UnauthorizedAccessException>(() => _ = service.UserId);
		}
	}
}
