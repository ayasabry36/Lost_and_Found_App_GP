//using GPV1.Filters;
//using GPV1.Models;
//using GPV1.Services;
//using Microsoft.AspNetCore.Authentication.JwtBearer;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.IdentityModel.Tokens;
//using System.IdentityModel.Tokens.Jwt;
//using System.Text.Json.Serialization;
//using System.Text;
//using Microsoft.AspNetCore.SignalR;
//using Microsoft.OpenApi.Models;

//using AspNetCoreRateLimit;

//public class Program
//{
//    public static void Main(string[] args)
//    {
//        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

//        var builder = WebApplication.CreateBuilder(args);
//        var configuration = builder.Configuration;

//        // 1. Database
//        builder.Services.AddDbContext<LostAndFoundContext>(options =>
//            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

//        // 2. Session
//        builder.Services.AddDistributedMemoryCache();
//        builder.Services.AddSession(options =>
//        {
//            options.Cookie.HttpOnly = true;
//            options.IdleTimeout = TimeSpan.FromMinutes(300);
//        });

//        // 3. SignalR (✅ Moved to correct place)
//        builder.Services.AddSignalR();

//        builder.Services.AddScoped<DescriptionGeneratorService>();

//        builder.Services.AddScoped<ItemMatchingRunner>();
//        builder.Services.AddScoped<MatchingService>(); // كمان لازم تسجل MatchingService

//        // 4. CORS
//        builder.Services.AddCors(options =>
//        {
//            options.AddPolicy("AllowAll", policy =>
//                policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
//        });

//        // 5. JWT Auth
//        var secretKey = configuration["Jwt:SecretKey"];
//        var issuer = configuration["Jwt:Issuer"];
//        var audience = configuration["Jwt:Audience"];

//        builder.Services.AddAuthentication(options =>
//        {
//            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
//        })
//        .AddJwtBearer(options =>
//        {
//            options.TokenValidationParameters = new TokenValidationParameters
//            {
//                ValidateIssuer = true,
//                ValidateAudience = true,
//                ValidateLifetime = true,
//                ValidateIssuerSigningKey = true,
//                ValidIssuer = issuer,
//                ValidAudience = audience,
//                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
//            };

//            // ✅ Support SignalR token from query string
//            options.Events = new JwtBearerEvents
//            {
//                OnMessageReceived = context =>
//                {
//                    var accessToken = context.Request.Query["access_token"];
//                    var path = context.HttpContext.Request.Path;
//                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
//                    {
//                        context.Token = accessToken;
//                    }
//                    return Task.CompletedTask;
//                }
//            };
//        });

//        builder.Services.AddAuthorization(); // ✅ BEFORE app.UseAuthorization()
//        builder.Services.AddScoped<EmailService>();
//        builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>(); // custom class below
//        builder.Services.AddHttpClient();
//        // 6. MVC + JSON
//        builder.Services.AddControllers(options =>
//        {
//            options.Filters.Add<ValidationFilter>();
//        }).AddJsonOptions(options =>
//        {
//            options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
//        });

//        builder.Services.AddEndpointsApiExplorer();
//        builder.Services.AddSwaggerGen(c =>
//        {
//            c.OperationFilter<SwaggerFileOperationFilter>();
//        });

//        var app = builder.Build();

//        // Pipeline
//        if (app.Environment.IsDevelopment())
//        {
//            app.UseSwagger();
//            app.UseSwaggerUI();
//        }


//        app.UseStaticFiles();
//        app.UseCors("AllowAll");
//        app.UseAuthentication();
//        app.UseAuthorization();
//        app.UseSession();
//        app.UseCookiePolicy();

//        app.MapControllers();

//        // ✅ Map SignalR Hub
//        app.MapHub<ChatHub>("/chatHub");

//        app.Run();
//    }
//}

using GPV1.Filters;
using GPV1.Models;
using GPV1.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json.Serialization;
using System.Text;
using Microsoft.AspNetCore.SignalR;
using Microsoft.OpenApi.Models;
using AspNetCoreRateLimit;
using Microsoft.Extensions.DependencyInjection;
using GPV1;
using GPV1.Middleware;


public class Program
{
    public static void Main(string[] args)
    {
        JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

        var builder = WebApplication.CreateBuilder(args);
        var configuration = builder.Configuration;

        // 1. Database
        builder.Services.AddDbContext<LostAndFoundContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        // 2. Session
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddSession(options =>
        {
            options.Cookie.HttpOnly = true;
            options.IdleTimeout = TimeSpan.FromMinutes(300);
        });

        // 3. SignalR
        builder.Services.AddSignalR();

        // 4. CORS
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowAll", policy =>
                policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
        });

        // 5. JWT Auth
        var secretKey = configuration["Jwt:SecretKey"];
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];

        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
            };

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/chatHub"))
                    {
                        context.Token = accessToken;
                    }
                    return Task.CompletedTask;
                }
            };
        });

        builder.Services.AddAuthorization();
        builder.Services.AddScoped<EmailService>();
        builder.Services.AddScoped<DescriptionGeneratorService>();
        builder.Services.AddScoped<ItemMatchingRunner>();
        builder.Services.AddScoped<MatchingService>();
        builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();
        builder.Services.AddHttpClient();

        // 6. Controllers
        builder.Services.AddControllers(options =>
        {
            options.Filters.Add<ValidationFilter>();
        }).AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
        });

        // 7. Swagger
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c =>
        {
            c.OperationFilter<SwaggerFileOperationFilter>();
        });

        // 8. Rate Limiting
       
        builder.Services.Configure<IpRateLimitOptions>(configuration.GetSection("IpRateLimiting"));
        builder.Services.Configure<ClientRateLimitOptions>(configuration.GetSection("ClientRateLimiting"));
        builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
        builder.Services.AddInMemoryRateLimiting();




        // Register custom resolver
        builder.Services.AddMemoryCache();
        builder.Services.Configure<GPV1.Middleware.UserRateLimitingOptions>(configuration.GetSection("UserRateLimiting"));
        builder.WebHost.UseUrls("http://0.0.0.0:5000");
        var app = builder.Build();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }


     


        //app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseCors("AllowAll");
        app.UseUserRateLimiting();
        app.UseClientRateLimiting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseSession();
        app.UseCookiePolicy();

        app.MapControllers();
        app.MapHub<ChatHub>("/chatHub");

        app.Run();
    }
}
