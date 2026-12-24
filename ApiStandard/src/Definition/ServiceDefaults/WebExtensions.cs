using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Perigon.AspNetCore.Convention;
using Perigon.AspNetCore.Converters;
using ServiceDefaults;
using ServiceDefaults.Middleware;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;

namespace ServiceDefaults;

public static class WebExtensions
{
    /// <summary>
    /// 注册和配置Web服务依赖
    /// </summary>
    /// <param name="builder"></param>
    /// <returns></returns>
    public static IServiceCollection AddMiddlewareServices(this WebApplicationBuilder builder)
    {
        builder.Services.ConfigureWebMiddleware(builder.Configuration);
        builder
            .Services.AddControllers()
            .ConfigureApiBehaviorOptions(o =>
            {
                o.InvalidModelStateResponseFactory = context =>
                {
                    return new CustomBadRequest(context, null);
                };
            })
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
                options.JsonSerializerOptions.Converters.Add(new DateOnlyJsonConverter());
            });
        return builder.Services;
    }

    /// <summary>
    /// 添加web服务组件，如身份认证/授权/swagger/cors
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <returns></returns>
    public static IServiceCollection ConfigureWebMiddleware(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddAuthentication(configuration);
        services.AddThirdAuthentication(configuration);

        services.AddAuthorize();
        services.AddCors(configuration);
        services.AddRateLimiter();
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
                | ForwardedHeaders.XForwardedProto
                | ForwardedHeaders.XForwardedHost;
        });

        services.AddOutputCache(options =>
        {
            options.AddPolicy("openapi", policy => policy.Expire(TimeSpan.FromMinutes(10)));
        });

        services.AddSwagger();
        services.AddLocalizer();
        return services;
    }

    public static WebApplication UseMiddlewareServices(this WebApplication app)
    {
        app.UseForwardedHeaders();

        if (app.Environment.IsProduction())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseStaticFiles();
        app.UseRequestLocalization();
        app.UseRouting();
        app.UseCors(app.Environment.IsProduction() ? WebConst.Limited : WebConst.Default);
        app.UseRateLimiter();
        app.UseOutputCache();

        if (!app.Environment.IsProduction())
        {
            app.MapSwagger().CacheOutput("openapi");
            app.UseSwaggerUI(options => options.SwaggerEndpoint("./v1/swagger.json", "v1"));
        }

        //app.UseMiddleware<JwtMiddleware>();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseAuthentication();

        // Tenant resolution is always enabled. Authenticated requests must carry a valid
        // TenantId; the seeded default tenant only guarantees catalog initialization.
        app.UseMiddleware<TenantResolutionMiddleware>();
        app.UseAuthorization();
        app.MapControllers();
        return app;
    }

    public static IServiceCollection AddSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            c.AddSecurityDefinition(
                "Bearer",
                new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "Please enter a valid token",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "Bearer",
                }
            );
            // Microsoft.OpenApi 2.0: requirement uses OpenApiSecuritySchemeReference keys
            c.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
            {
                { new OpenApiSecuritySchemeReference("Bearer"), new List<string>() },
            });

            c.SwaggerDoc(
                "v1",
                new OpenApiInfo
                {
                    Title = AppDomain.CurrentDomain.FriendlyName,
                    Description =
                        "Admin API 文档. 更新时间:" + DateTime.Now.ToString("yyyy-MM-dd H:mm:ss"),
                    Version = "v1",
                }
            );

            var xmlFiles = Directory.GetFiles(
                AppContext.BaseDirectory,
                "*.xml",
                SearchOption.TopDirectoryOnly
            );
            foreach (var item in xmlFiles)
            {
                try
                {
                    c.IncludeXmlComments(item, includeControllerXmlComments: true);
                }
                catch (Exception) { }
            }
            c.SupportNonNullableReferenceTypes();
            c.DescribeAllParametersInCamelCase();
            c.CustomOperationIds(
                (z) =>
                {
                    var descriptor = (ControllerActionDescriptor)z.ActionDescriptor;
                    return $"{descriptor.ControllerName}_{descriptor.ActionName}";
                }
            );
            c.CustomSchemaIds(type => type.FullName ?? type.Name);
            c.SchemaFilter<SwaggerSchemaFilter>();
            c.OperationFilter<SwagerOperationFilter>();
        });
        return services;
    }

    /// <summary>
    /// 添加速率限制
    /// </summary>
    /// <param name="services"></param>
    /// <returns></returns>
    public static IServiceCollection AddRateLimiter(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // for limited policy
            options.AddPolicy(
                WebConst.Limited,
                context =>
                {
                    var remoteIpAddress = context.Connection.RemoteIpAddress;
                    return !IPAddress.IsLoopback(remoteIpAddress!)
                        ? RateLimitPartition.GetFixedWindowLimiter(
                            remoteIpAddress!.ToString(),
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 10,
                                Window = TimeSpan.FromSeconds(60),
                                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                                QueueLimit = 3,
                            }
                        )
                        : RateLimitPartition.GetNoLimiter(remoteIpAddress!.ToString());
                }
            );

            // 全局限制 每10秒100次
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, IPAddress>(context =>
            {
                IPAddress? remoteIpAddress = context.Connection.RemoteIpAddress;

                return !IPAddress.IsLoopback(remoteIpAddress!)
                    ? RateLimitPartition.GetFixedWindowLimiter(
                        remoteIpAddress!,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 100,
                            Window = TimeSpan.FromSeconds(10),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 3,
                        }
                    )
                    : RateLimitPartition.GetNoLimiter(IPAddress.Loopback);
            });
        });
        return services;
    }

    /// <summary>
    /// 添加本地化支持
    /// </summary>
    /// <param name="services"></param>
    /// <returns></returns>
    public static IServiceCollection AddLocalizer(this IServiceCollection services)
    {
        services.AddLocalization();
        services.AddRequestLocalization(options =>
        {
            //  add more cultures if needed
            var supportedCultures = new[] { "zh-CN", "en-US" };
            options
                .SetDefaultCulture(supportedCultures[0])
                .AddSupportedCultures(supportedCultures)
                .AddSupportedUICultures(supportedCultures);
            options.FallBackToParentCultures = true;
            options.FallBackToParentUICultures = true;
            options.ApplyCurrentCultureToResponseHeaders = true;
        });

        services.AddSingleton<Localizer>();
        return services;
    }

    /// <summary>
    /// 添加 jwt 验证
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public static IServiceCollection AddAuthentication(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var jwt = configuration.GetSection(JwtOption.ConfigPath).Get<JwtOption>();
        var oauth = configuration.GetSection(OAuthOption.ConfigPath).Get<OAuthOption>();
        var useJwt = jwt != null
            && !string.IsNullOrWhiteSpace(jwt.Sign)
            && !string.IsNullOrWhiteSpace(jwt.ValidIssuer)
            && !string.IsNullOrWhiteSpace(jwt.ValidAudiences);
        var useOAuth = oauth != null
            && Uri.TryCreate(oauth.Issuer, UriKind.Absolute, out var issuer)
            && (issuer.Scheme == Uri.UriSchemeHttps
                || (!oauth.RequireHttpsMetadata && issuer.Scheme == Uri.UriSchemeHttp))
            && !string.IsNullOrWhiteSpace(oauth.Audience);

        if (!useJwt && !useOAuth
            && !HasProvider(configuration, "Microsoft")
            && !HasProvider(configuration, "Google"))
        {
            // 保留授权检查，避免未配置认证时受保护的接口被放行。
            services.AddAuthentication("Disabled")
                .AddScheme<AuthenticationSchemeOptions, DisabledAuthenticationHandler>("Disabled", null);
            services.AddOptions<AuthenticationOptions>().Configure<ILoggerFactory>((_, factory) =>
                factory.CreateLogger(typeof(WebExtensions)).LogWarning(
                    "Authentication 未配置有效的认证方式，受保护的接口将返回 401。"));
            return services;
        }

        const string bearer = JwtBearerDefaults.AuthenticationScheme;
        const string cookies = CookieAuthenticationDefaults.AuthenticationScheme;
        var authentication = services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = useJwt || useOAuth ? bearer : cookies;
            options.DefaultChallengeScheme = options.DefaultAuthenticateScheme;
            options.DefaultSignInScheme = cookies;
        }).AddCookie(cookies);

        if (useJwt && useOAuth)
        {
            authentication.AddScheme<AuthenticationSchemeOptions, CombinedBearerHandler>(
                bearer, options => options.ForwardChallenge = "Jwt");
        }

        if (useJwt)
        {
            authentication.AddJwtBearer(useOAuth ? "Jwt" : bearer, options =>
            {
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt!.Sign)),
                    ValidIssuer = jwt.ValidIssuer,
                    ValidAudience = jwt.ValidAudiences,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ValidateIssuerSigningKey = true,
                };
            });
        }

        if (useOAuth)
        {
            authentication.AddJwtBearer(useJwt ? "OAuth" : bearer, options =>
            {
                options.SaveToken = true;
                // 通过签发者的 OIDC 发现文档获取签名密钥。
                options.Authority = oauth!.Issuer;
                options.RequireHttpsMetadata = oauth.RequireHttpsMetadata;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = oauth.Issuer,
                    ValidAudience = oauth.Audience,
                };
            });
        }
        return services;
    }

    private static bool HasProvider(IConfiguration configuration, string provider)
    {
        var section = configuration.GetSection($"Authentication:{provider}");
        return Utils.NoEmptyItem(section["ClientId"], section["ClientSecret"], section["CallbackUrl"])
            && section["CallbackUrl"]!.StartsWith('/');
    }

    private sealed class DisabledAuthenticationHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.NoResult());
    }

    // 先在本地验证，失败时再使用 OAuth 的发现文档和签名密钥。
    private sealed class CombinedBearerHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var result = await Context.AuthenticateAsync("Jwt");
            return result.Failure == null ? result : await Context.AuthenticateAsync("OAuth");
        }
    }

    /// <summary>
    /// 添加第三方认证（如微软）
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <returns></returns>
    public static IServiceCollection AddThirdAuthentication(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var section = configuration.GetSection("Authentication");
        var msClientId = section.GetValue<string>("Microsoft:ClientId");
        var msClientSecret = section.GetValue<string>("Microsoft:ClientSecret");
        var msCallBackUrl = section.GetValue<string>("Microsoft:CallbackUrl");

        if (HasProvider(configuration, "Microsoft"))
        {
            services
                .AddAuthentication()
                .AddMicrosoftAccount(
                    MicrosoftAccountDefaults.AuthenticationScheme,
                    options =>
                    {
                        options.AuthorizationEndpoint =
                            "https://login.microsoftonline.com/consumers/oauth2/v2.0/authorize";
                        options.TokenEndpoint =
                            "https://login.microsoftonline.com/consumers/oauth2/v2.0/token";
                        options.ClientId = msClientId!;
                        options.ClientSecret = msClientSecret!;
                        options.CallbackPath = msCallBackUrl;
                        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                    }
                );
        }

        var googleClientId = section.GetValue<string>("Google:ClientId");
        var googleClientSecret = section.GetValue<string>("Google:ClientSecret");
        var googleCallBackUrl = section.GetValue<string>("Google:CallbackUrl");
        if (HasProvider(configuration, "Google"))
        {
            services
                .AddAuthentication()
                .AddGoogle(options =>
                {
                    options.ClientId = googleClientId!;
                    options.ClientSecret = googleClientSecret!;
                    options.CallbackPath = googleCallBackUrl;
                    options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                });
        }

        return services;
    }

    public static IServiceCollection AddCors(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var section = configuration.GetSection("Cors");
        //get origins array
        var origins = section?.GetSection("AllowedOrigins").Get<string[]>() ?? [];

        var allowedSubdomains = section?.GetValue<bool>("AllowedSubdomains") ?? false;

        services.AddCors(options =>
        {
            options.AddPolicy(
                WebConst.Default,
                builder =>
                {
                    builder.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
                }
            );
            options.AddPolicy(
                WebConst.Limited,
                builder =>
                {
                    builder.WithOrigins(origins).AllowAnyMethod().AllowAnyHeader();
                    if (allowedSubdomains)
                    {
                        builder.SetIsOriginAllowedToAllowWildcardSubdomains();
                    }
                }
            );
        });
        return services;
    }

    public static IServiceCollection AddAuthorize(this IServiceCollection services)
    {
        services
            .AddAuthorizationBuilder()
            .AddPolicy(
                WebConst.Default,
                policy => policy.RequireAuthenticatedUser().RequireClaim(CustomClaimTypes.TenantId)
            )
            .AddPolicy(
                WebConst.User,
                policy => policy
                    .RequireClaim(CustomClaimTypes.TenantId)
                    .RequireRole(WebConst.User, WebConst.AdminUser, WebConst.SuperAdmin)
            );

        return services;
    }
}
