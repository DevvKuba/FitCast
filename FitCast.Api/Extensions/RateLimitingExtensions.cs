using FitCast.Api.DTOs;
using FitCast.Api.Helpers;
using FitCast.Api.Helpers.Messages;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace FitCast.Api.Extensions
{
    internal static class RateLimitingExtensions
    {
        internal static IServiceCollection AddAccountRateLimiting(this IServiceCollection services, IWebHostEnvironment environment)
        {
            bool isTesting = environment.IsEnvironment("Testing");

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
                    CreatePerIpPartition(httpContext, RateLimitPolicies.AuthPermitLimit, RateLimitPolicies.AuthWindow, isTesting));

                options.AddPolicy(RateLimitPolicies.Email, httpContext =>
                    CreatePerIpPartition(httpContext, RateLimitPolicies.EmailPermitLimit, RateLimitPolicies.EmailWindow, isTesting));

                options.OnRejected = async (context, cancellationToken) =>
                {
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                    }

                    var response = new ApiResponseDto<string> { Data = null, Message = CommonMessages.TooManyRequests, Success = false };
                    await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken);
                };
            });

            return services;
        }

        private static RateLimitPartition<string> CreatePerIpPartition(HttpContext httpContext, int permitLimit, TimeSpan window, bool isTesting)
        {
            if (isTesting)
            {
                return RateLimitPartition.GetNoLimiter("testing");
            }

            string clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueLimit = 0
            });
        }
    }
}
