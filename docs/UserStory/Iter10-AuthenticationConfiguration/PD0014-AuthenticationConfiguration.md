# PD0014 认证配置驱动的授权验证

两套模板的 `WebExtensions.cs` 根据 `Authentication` 配置中实际存在且有效的认证配置注册认证方案，并注入对应的授权验证服务。认证配置可以同时启用多个登录方式，本地 JWT、OAuth/OIDC 以及已配置的第三方登录应分别参与注册和授权验证。

认证是否启用由各配置的完整性和有效性决定，例如 JWT 需要签名、签发者和受众，OAuth/OIDC 需要可用于 OIDC 发现的 Issuer 和非空 Audience，第三方登录需要完整的客户端凭据和回调地址。`Components` 只保留组件能力配置，不再承载认证类型开关或 `AuthType` 选项。

授权中间件和验证注入必须覆盖所有已启用的认证方案。未配置或配置无效的认证方式不应注册不完整的 scheme，也不应阻止其他有效认证方式工作。ApiStandard 和 MiniApi 的配置键、行为和默认值保持一致，已有仅配置单一认证方式的项目继续可用。

## 验收标准

- `ComponentOption` 不包含 `AuthType`，模板配置示例不再通过 `Components` 选择认证方式。
- `WebExtensions.cs` 不读取 `Components.AuthType` 判断认证，改为逐项检查 `Authentication` 下的有效配置。
- 同时配置多种有效认证方式时，各 scheme 均完成注册，并注入对应的认证/授权验证服务。
- 缺少凭据、回调地址或 Issuer 等关键字段的配置不会注册对应 scheme；其他有效 scheme 仍可用。
- ApiStandard 和 MiniApi 的实现及配置契约一致。



## 默认方案

仅配置一种令牌时使用 Bearer。两种令牌同时启用时，Bearer 先验证本地 JWT，失败后再通过 OAuth 验证。仅启用第三方登录时默认使用 Cookie。Microsoft 和 Google 回调使用 Cookie 登录。OAuth 的 Issuer 默认留空，启用时填写支持 OIDC 发现的签发者 URL。Audience 默认为当前服务名。没有有效配置时记录警告，公开接口可用，受保护接口返回 401。
