# 项目跟踪

- PD0019 / PT0019：MiniApi 运行库及迁移工具升级到 0.4.4。旧工具 0.4.3 无法识别新版 DefaultDbContext，升级后 migrations list 正常。构建、打包、生成项目及 PostgreSQL 18 上的列表和数组筛选、批量软删除和物理删除验证通过。生成项目的临时 AppHost 使用独立 PostgreSQL 和内存缓存，29 项测试通过。

- PD0018 / PT0018：MiniApi 使用 Perigon.PostgreSQL.Tools 0.4.3 生成迁移和快照，ApiService 启动时自动执行。打包、生成项目构建和 win-x64 Native AOT 发布通过。PostgreSQL 18 验证首次迁移、重启幂等、增量加列保留原数据及未知迁移阻止启动。原 AppHost 测试中 ApiService 未就绪且清理连接超时。生成项目临时改用独立 PostgreSQL 和内存缓存后，29 项测试全部通过。

- PD0015 / PT0015：两个模板的 AI 工作流在编写、修改或生成 C# 后使用 `dotnet format` 格式化本次变更的文件。 两个模板的 .editorconfig 均建议采用块体方法和 Allman 换行风格。

- PD0016 / PT0016：WebExtensions 统一注册认证。各方案支持独立开关，使用原生 Options 定制已注册方案。

- PD0017 / PT0017：两套 Angular 模板将 `.material-symbols-outlined` 固定为 24px，修复 Material 图标在列表和菜单中与文字垂直不居中的问题。

- 2026-12-29：两套 Angular 模板为 Material Symbols 指定 24px 字号，使图标字形与 `mat-icon` 外盒一致，修复列表和菜单中的视觉垂直对齐问题；设计与计划见 PD0017、PT0017。

- 2026-12-21：新增认证配置驱动的授权验证需求。两个模板根据 `Authentication` 下的有效配置注册认证方案和授权验证，允许多种登录方式并存，并移除 `ComponentOption.AuthType`；设计与计划见 PD0014、PT0014。OAuth 使用 Issuer 和 Audience，未配置有效认证时记录警告，受保护接口返回 401。

- 2026-11-22：MiniApi 升级到 Aspire 17.0.0，迁移 AppHost SDK 和 ApiService 项目注册，并启用 PostgreSQL 和 Redis REPL。方案与验证见 PD0005、PT0005。

- 2026-11-19：MiniApi 模板 Angular 前端升级至 22.3.0，锁定 CLI/Build/Material/CDK/Compiler CLI、TypeScript 6.0.3 及 Node/pnpm engines；同步 Angular reference 的 Agent Skills、业务模块拆分和入口路由约定，验证冻结安装与 `pnpm build`，详见 PT0010。

- 2026-11-19：MiniApi 改用 Native AOT 兼容的 `DbSet` 自动属性，方案与验证见 PT0012。

- 2026-11-13：MiniApi 数据库初始化改用 `FirstOrDefaultAsync`，修复 async-only PostgreSQL 查询提供程序拒绝同步执行的问题；验证见 PT0011。
- 2026-11-13：修复 MiniApi Angular 登录仍调用旧 Admin API 的问题，启用开发服务器代理转发到 ApiService；验证见 PT0010。
- 2026-11-12：MiniApi 升级至 .NET 11、Aspire 13.6.5 和最新依赖，MailKit 5 兼容性已适配；验证见 PT0007、PT0008。
- 2026-11-12：ApiStandard 与 MiniApi 的邮件发送服务适配 MailKit 5；两套解决方案构建验证见 PT0009。
- 2026-11-11：MiniApi 显式启用 .NET 11 Runtime Async，WSL Containers 运行验证见 PT0008。
- 2026-11-12：MiniApi 将 Perigon.PostgreSQL 升级至 0.3.1，验证数据库不存在时的创建路径见 PT0008。
- 2026-11-12：MiniApi 移除 Mapster 和运行时映射扩展，转换规则写入 backend skill；验证见 PT0008。
- 2026-11-11：MiniApi 升级至 .NET 11，SDK、运行时包、镜像和 CI 同步；验证见 PT0008。
- 2026-11-06：MiniApi 源生成器切回包引用，Native AOT 和 Docker 发布默认改用 `linux-x64`。
- 2026-11-06：撤销 MiniApi 编译前 JSON 自动扫描实验，改由 Perigon CLI 的 `aot jsonContext` 命令显式生成 `ApiJsonSerializerContext`；CLI 命令仍处于开发阶段，验证和发布版本待完成。
- 2026-10-30：两套模板统一内置 PostgreSQL；ApiStandard 移除 SQL Server 支持，验证见 PT0006。

- 2026-10-29：MiniApi 升级 Perigon.PostgreSQL 至 0.2.0，统一数据库上下文；验证情况见 PT0005。
- 2026-11-04：调整 MiniApi 用户业务逻辑至 `CommonMod`，通过源生成器自动注册模块与 Manager，修复启动失败；排除旧生成文件造成的误判，验证情况见 PT0005。
- 2026-11-05：MiniApi 改用 Perigon.PostgreSQL 的上下文选项注入与实体索引特性，整理模块 DTO 和 Perigon skill；验证见 PT0005。
- 2026-11-05：MiniApi 按实体命名 UserEndpoints，并启用 Perigon.PostgreSQL 上下文池、连接池与 OpenTelemetry；验证见 PT0005。
- 2026-11-05：登录接口组改为 User，路由调整为 `/api/users/login` 并补充 OpenAPI 元数据；验证见 PT0005。
- 2026-11-05：MiniApi 新增非生产环境 Swagger UI，修复本地 Angular 依赖安装并兼容无前端模板；验证见 PT0005。
- 2026-11-05：登录接口使用强类型 Minimal API 返回值，去除可自动推断的 OpenAPI 元数据配置；验证见 PT0005。
- 2026-11-05：MiniApi 增加 `ApiResult<T>`，简化成功与统一错误结果并集中提供 OpenAPI 元数据；验证见 PT0005。
- 2026-11-05：MiniApi 错误 helper 延迟获取请求标识，移除登录 Endpoint 对 `HttpContext` 的依赖；验证见 PT0005。
- 2026-11-05：MiniApi 移除自定义错误类型并改用 ASP.NET Core Problem Details；验证见 PT0005。
- 2026-11-05：MiniApi 启用跨程序集自动验证，并以基于 Problem Details 的 `ErrorResult` 统一错误响应；验证见 PT0005。
- 2026-11-05：审核 MiniApi 异常与错误响应，修复内容协商回退及异常处理中断场景，评估 AOT JSON 源生成方案；验证见 PT0005。
- 2026-11-05：MiniApi 错误 helper 改为传入资源键，由统一 writer 解析本地化详情；验证见 PT0005。
- 2026-11-06：此前的 MiniApi 编译前 JSON 自动扫描实验标记为已弃用；MiniApi 的其他源生成能力已恢复使用已发布的 NuGet 包。JSON context 改由 Perigon CLI 的 `aot jsonContext` 显式生成，CLI 尚未完成验证和发布。
- 2026-11-19：MiniApi 补齐 CMSMod、ResourceMod 依赖的数据库工厂和授权策略，限制 PostgreSQL 实体生成器作用范围。使用本地模板包和 CLI 在全新项目中安装两模块，通过 Windows x64 Native AOT 发布、原生启动、OpenAPI 和 PostgreSQL 冒烟验证。

- 2026-11-24：MiniApi 切换标准 annotated enumerations，设计和验证见 PT0013。

- 2026-11-24：共享生成器增加 MiniApi 枚举编译期发现；新版包尚未发布，模板暂用手动回退，验证见 PT0013。
- 2026-11-24：确定以跨平台 MSBuild target/task 生成 `enum-meta.generated.xml`，并让 Web 项目嵌入及输出该文件；新版包发布前不切换默认依赖，构建产物和发布后 AOT 验证待 PT0013 完成。

- 2026-11-24：两套模板依赖改为 SourceGeneration 1.1.2；专用工作流已上传该包，1.1.2 公开包验证失败，随后以修复版本取代。

- 2026-11-24：公开源验证发现 SourceGeneration 1.1.2 缺构建任务 DLL，模板恢复 1.1.1，修复冷构建打包后需另发新版本。

- 2026-11-24：SourceGeneration 1.1.3 在 Linux 干净检出下验证包内容和 Web 项目 XML 生成后成功上传 NuGet；两套模板已切换，纯公开 NuGet 源和全新缓存的新项目构建、发布 XML 验证通过。

- 2026-11-26：两个模板的分析器源码支持从 `ModuleDemand/<ModuleName>` 生成 scoped 注册。本地包 `1.1.4-local` 的隔离项目通过 Debug 和 Windows x64 Native AOT 发布运行，覆盖多接口共享实例及不同作用域隔离。公开依赖仍为 1.1.3。

- 2026-11-26：SourceGeneration 1.1.4 已通过独立发布工作流。随后将接口匹配收紧为 `I<模块名>…Demand`，MiniApi 和 ApiStandard 以 1.1.5 为依赖。

- 2026-11-26：本地使用 1.1.5 候选包验证枚举元数据、Demand 的正反匹配及两个模板宿主构建，`Perigon.templates 11.0.0` 打包通过。前两次发布因 1.1.5 尚未进入公开源索引而失败。确认 1.1.5 可下载后，第三次完成公开源还原、构建、测试和 NuGet 发布。[模板发布运行记录](https://github.com/AterDev/Perigon.template/actions/runs/45794479468)
