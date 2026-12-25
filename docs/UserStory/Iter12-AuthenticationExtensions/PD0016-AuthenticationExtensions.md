# PD0016 Web 认证配置与注册

两个模板都保留 Program.cs 的 `builder.AddMiddlewareServices()`。WebExtensions.ConfigureWebMiddleware 调用 `services.AddAuthentication(configuration)` 和 `services.AddAuthorize()`，分别处理认证和授权。无需在 Program.cs 再次注册。

## 切换方案

Jwt、OAuth、Microsoft、Google 各自的 Enabled 默认为 true，缺少必要字段时跳过该方案。可以只设置 `Authentication__Jwt__Enabled=false` 禁用本地验证。方案在启动时确定。定制已注册的处理器时，使用 ASP.NET Core 的命名 Options。单一令牌方案使用 Bearer，双方案分别使用 Jwt 和 OAuth。

```csharp
builder.AddMiddlewareServices();
builder.Services.PostConfigure<JwtBearerOptions>("Bearer", options => options.SaveToken = false);
```

## 配置与行为

- WebExtensions.cs 从 Authentication 配置节选择方案，使用 Configure 绑定 AuthenticationOption 和 JwtOption。
- WebExtensions.Authentication.cs 是同一类的私有实现。AddLocalJwt 和 AddOAuthBearer 各自配置令牌验证。双方案优先本地 JWT，失败后再验证 OAuth。Microsoft 和 Google 共用登录配置。
- 仅在启用有效本地 JWT 时注册 JwtService。JwtService 沿用 IOptions<JwtOption>。
- 所有方案均不可用时记录警告，公开端点仍可用，受保护端点返回 401。标准模板的外部登录入口和回调只调用已注册的指定方案。
