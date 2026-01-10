using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace GPV1.Middleware
{
    public class UserRateLimitingOptions
    {
        public int Limit { get; set; }
        public TimeSpan Period { get; set; }
    }

    public class UserRateLimitingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _cache;
        private readonly UserRateLimitingOptions _options;

        public UserRateLimitingMiddleware(RequestDelegate next, IMemoryCache cache, IOptions<UserRateLimitingOptions> options)
        {
            _next = next;
            _cache = cache;
            _options = options.Value;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string userKey = context.User.Identity?.IsAuthenticated == true
                ? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "anonymous"
                : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            string cacheKey = $"RateLimit_{userKey}";

            // 🛡️ تأكد أن الفترة المستخدمة صالحة (موجبة)
            var validPeriod = _options.Period > TimeSpan.Zero ? _options.Period : TimeSpan.FromMinutes(5);

            var entry = _cache.GetOrCreate(cacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = validPeriod;
                return new RateLimitCounter { Count = 0, StartTime = DateTime.UtcNow };
            });

            if (entry.Count >= _options.Limit)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.Response.WriteAsync("Too many requests. Please wait.");
                return;
            }

            entry.Count++;
            _cache.Set(cacheKey, entry, validPeriod);

            await _next(context);
        }

        private class RateLimitCounter
        {
            public int Count { get; set; }
            public DateTime StartTime { get; set; }
        }
    }

    public static class UserRateLimitingMiddlewareExtensions
    {
        public static IApplicationBuilder UseUserRateLimiting(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<UserRateLimitingMiddleware>();
        }
    }
}
