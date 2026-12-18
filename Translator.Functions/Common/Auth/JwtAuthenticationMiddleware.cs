using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.DependencyInjection;


namespace Translator.Functions.Common.Auth
{
	public sealed class JwtAuthenticationMiddleware(
	IHttpContextAccessor httpContextAccessor) : IFunctionsWorkerMiddleware
	{
		public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
		{
			var httpContext = context.GetHttpContext();
			if (httpContext is not null)
			{
				var authService = httpContext.RequestServices.GetRequiredService<IAuthenticationService>();
				var result = await authService.AuthenticateAsync(httpContext, JwtBearerDefaults.AuthenticationScheme);

				if (!result.Succeeded || result.Principal is null)
				{
					throw new UnauthorizedAccessException("Valid authentication credentials are required to access this resource.");
				}

				httpContext.User = result.Principal;
				httpContextAccessor.HttpContext = httpContext;
			}

			await next(context);
		}
	}
}
