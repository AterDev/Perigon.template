# 说明

本项目基于 `ASP.NET Core Minimal API / NativeAOT / Aspire / Perigon.PostgreSQL` 技术栈，提供结构清晰的轻量接口服务模板，适合需要高性能、低资源占用、并且对 AI 工具友好的后端项目。

## MiniApi 模板的作用

启用 Angular 前端时，Aspire 会自动运行 `pnpm install`。如果 pnpm 需要重建 `node_modules`，安装会自动继续，无需终端确认。

此模板需要 .NET 11 SDK（11.0.100 或兼容版本）及与 Aspire 17.0.0 匹配的 Aspire CLI。

MiniApi 模板主要用于快速生成一套以 Minimal API 为核心的轻量后端工程，强调：

- 更小的启动开销与更低的运行资源占用。
- NativeAOT 发布与高性能接口场景支持。
- 以 `Endpoints / Managers / Models / Services` 为主的直观开发结构。
- 与 `Perigon.PostgreSQL` 配合使用，适合轻量数据接口与微服务项目。

## 适用场景

- 内部系统接口、网关接口、轻量微服务。
- 对启动速度、内存占用、部署体积有较高要求的服务。
- 需要较强 AOT 发布能力的生产环境项目。
- 希望代码结构更直接、便于 AI/代码生成工具理解和维护的后端工程。

## 根目录

- docs: 项目文档存储目录
- scripts： 项目脚本文件目录
- src：项目代码目录
- test：测试项目目录
- .config：配置文件目录

## 代码目录src

* `src/Perigon/Perigon.AspNetCore`: 基础类库，提供基础帮助类。
* `src/Definition/ServiceDefaults`: 是提供基础的服务注入的项目。
* `src/Definition/Entity`: 包含所有的实体模型，按模块目录组织。
* `src/Definition/EntityFramework`: 实体与数据库定义，基于 Perigon.PostgreSQL
* `src/Services/ApiService`: 接口服务项目，基于 ASP.NET Core Minimal API
	* `src/Services/ApiService/Endpoints`: Minimal API endpoint group 定义目录
* `src/Modules/CommonMod`: 用户业务 Manager、DTO 和初始化服务

## 项目运行

项目基于 `Aspire`，需要安装`wslc`或`docker`容器支持本地环境。

`.NET 11 SDK`是前置安装项，然后安装`aspire cli`.

启动项目：

```pwsh
aspire start --non-interactive
```

生成项目时选择 `--frontType Angular` 可包含并通过 AppHost 启动 Angular 前端，`--frontType None` 不创建前端资源。非生产环境的 OpenAPI JSON 位于 `/openapi/v1.json`，Swagger UI 位于 `/swagger`。

## 数据库迁移

实体、`DbSet` 或映射变更影响表、列、索引或约束时，必须使用项目本地的 `Perigon.PostgreSQL.Tools` 生成迁移和模型快照，审查后与模型变更一起提交。禁止手写或手改迁移和快照，禁止用 EF 迁移、直接改库或初始化 SQL 绕过迁移。

在项目根目录执行以下命令，将 `AddUserDisplayName` 换成本次变更的名称。

```pwsh
dotnet tool restore
dotnet perigon migrations add AddUserDisplayName --project src/Definition/EntityFramework/EntityFramework.csproj --context DefaultDbContext
```

检查 `src/Definition/EntityFramework/Migrations` 下的迁移和 `DefaultDbContextModelSnapshot.cs`，特别留意删列、重建表和数据丢失风险。

ApiService 启动时由 `DatabaseInitService` 调用 `MigrateAsync`，按历史记录自动应用待执行迁移，再初始化数据。迁移失败时服务启动失败。服务账号需要相应的建表和变更权限。日常开发无需手动执行 `database update`。

旧项目若已用 `EnsureCreatedAsync` 建表且没有迁移历史，首次升级前先备份，在仅包含与现有结构一致的初始迁移时使用该工具的 `database baseline` 校验并登记基线。校验失败时先核对差异，禁止直接重放建表迁移。

## AOT 与数据访问

- 本模板不使用 MVC Controller、EF Core、EF migration 和多租户。
- MiniApi 的业务逻辑和 DTO 放在 `src/Modules` 下，接口放在 `ApiService`。
- Endpoint 目录中定义 endpoint group，继承 `RestEndpointBase` 并实现 `public static void MapEndpoints(IEndpointRouteBuilder endpoints)`。
- OpenAPI 文档地址为 `/openapi/v1.json`，服务项目与共享模型项目默认生成 XML 文档，XML 注释会由 `Microsoft.AspNetCore.OpenApi` 源生成器写入 OpenAPI 文档。Endpoint handler 应使用 public static typed Minimal API 方法，避免 `RequestDelegate` 风格导致 OpenAPI 无法描述接口。
- 数据访问只使用 `Perigon.PostgreSQL`。`DefaultDbContext` 通过 `AddDbContextPool` 注册并启用 OpenTelemetry。新增实体时，声明 `public DbSet<TEntity> Entities { get; set; }`，源生成器负责初始化该属性并生成 Native AOT 所需的模型元数据。
- `ApiService` 默认按 NativeAOT 方式发布，可直接执行 `dotnet publish src/Services/ApiService/ApiService.csproj -c Release`。

当前模板没有独立单元测试项目。需要 Docker/Podman 和真实服务时，运行 `tests/ApiTest` 中标记为 `Integration` 的测试。

## 文档

- [快速入门](https://dusi.dev/docs/Perigon/zh-CN/10.0/%E5%BF%AB%E9%80%9F%E5%85%A5%E9%97%A8.html)
- [项目模板](https://dusi.dev/docs/Perigon/zh-CN/10.0/%E9%A1%B9%E7%9B%AE%E6%A8%A1%E6%9D%BF/%E6%A6%82%E8%BF%B0.html)
- [开发规范](https://dusi.dev/docs/Perigon/zh-CN/10.0/%E6%9C%80%E4%BD%B3%E5%AE%9E%E8%B7%B5/%E5%BC%80%E5%8F%91%E8%A7%84%E8%8C%83%E4%B8%8E%E7%BA%A6%E5%AE%9A.html)


完整文档请阅读[Perigon官方文档](https://dusi.dev/docs/Perigon.html)。

## 后台任务与初始化

- 模块提供可调用的执行方法。实际发布的宿主实现并注册后台任务，负责调度、日志和取消。数据库种子数据由模块静态方法接收现有 DbContext 与 CancellationToken，宿主在数据库结构就绪后调用。
