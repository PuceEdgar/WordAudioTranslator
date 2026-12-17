using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Translator.Functions.Common.Exceptions
{
	public sealed class GlobalExceptionMiddleware : IFunctionsWorkerMiddleware
	{
		ILogger<GlobalExceptionMiddleware> _logger;

		public GlobalExceptionMiddleware(ILogger<GlobalExceptionMiddleware> logger)
		{
			_logger = logger;
		}

		public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
		{
			try
			{
				await next(context);
			}
			catch (Exception ex)
			{
				_logger.LogError(
				ex,
				"Unhandled exception in function {FunctionName} (InvocationId: {InvocationId})",
				context.FunctionDefinition.Name,
				context.InvocationId);

				var httpRequestData = await context.GetHttpRequestDataAsync();
				if (httpRequestData is null)
				{
					// Non-HTTP trigger (e.g., QueueTrigger): re-throw so Azure Functions retry/poison-queue policy handles it
					throw;
				}

				var problem = new ProblemDetails
				{
					Status = (int)HttpStatusCode.InternalServerError,
					Title = "An unexpected error occurred.",
					Detail = "Please try again later or reference the trace ID.",
					Instance = httpRequestData.Url.AbsolutePath
				};

				problem.Extensions["traceId"] = context.InvocationId;

				var response = httpRequestData.CreateResponse(HttpStatusCode.InternalServerError);
				response.Headers.Add("Content-Type", "application/problem+json; charset=utf-8");
				await response.WriteStringAsync(JsonSerializer.Serialize(problem, JsonDefaults.Options));

				context.GetInvocationResult().Value = response;
			}
		}
	}
}
