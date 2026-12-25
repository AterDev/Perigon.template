# PT0016 Web 认证配置与注册

- [x] 两套模板统一由 WebExtensions 读取配置并注册方案。Program.cs 沿用原 Web 入口。
- [x] 将 JWT 与 OAuth 配置封装为私有方法，复用第三方登录配置。
- [x] 通过 Web 注册入口验证无有效配置和 PostConfigure 定制场景。覆盖令牌签发、JWT/OAuth 组合与外部登录开关。

## 验证结果

两套解决方案已格式化并构建通过，零警告零错误。隔离全局数据库钩子后，各通过 14 项认证测试，包含命名 Bearer 选项的 PostConfigure 定制。未运行完整集成测试或真实外部账户登录。

MiniApi win-x64 Native AOT 发布成功，仍有 9 条裁剪和 AOT 分析警告。NuGet 包内 20 个变更文件与源码一致，两套模板均生成项目并验证单参数调用。
