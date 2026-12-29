# 产品需求总览

> 本文档只记录 Perigon 模板仓库的产品目标、范围和迭代目录。具体需求与验收场景按迭代、功能模块编写在 `Iter*/PD####-Name.md`。

## 产品背景

Perigon.template 维护 ApiStandard 和 MiniApi 两套 .NET 项目模板，并为 Perigon.CLI 提供服务项目生成能力。

## 产品目标与成功指标

- 模板生成项目不携带仓库内部维护文档。
- 模板和 CLI 使用稳定的 NuGet 源代码生成器包。
- 两套模板的源代码生成能力保持一致，并可通过构建、测试和 Native AOT 验证。

## 总体范围

### 包含

- ApiStandard、MiniApi 模板及 Perigon.CLI 的模板生成逻辑。
- 模板包、源代码生成器包和 Perigon 文档的版本与兼容性维护。

### 不包含

- 业务项目自身的产品需求、部署配置和运行数据。

## 迭代与产品设计目录

| Iteration | Product Design | Module | Status | Summary |
|---|---|---|---|---|
| `Iter0-Initial` | [PD0001-Initial](./Iter0-Initial/PD0001-Initial.md) | TemplateAndCli | complete | 统一源代码生成器 NuGet 消费方式并合并两套模板的生成能力 |
| `Iter1-DataAccess` | [PD0002-ApiStandardDataAccess](./Iter1-DataAccess/PD0002-ApiStandardDataAccess.md) | DataAccess | in-progress | 评估多租户和 EF 数据访问，分批修复兼容性影响较小的问题 |
| `Iter2-ApiBehavior` | [PD0003-ApiBehavior](./Iter2-ApiBehavior/PD0003-ApiBehavior.md) | ApiBehavior | complete | 为用户角色 ID 和 ApiStandard 自动验证错误定义一致的响应契约 |
| `Iter3-DependencyRefresh` | [PD0004-DependencyRefresh](./Iter3-DependencyRefresh/PD0004-DependencyRefresh.md) | DependencyManagement | complete | 更新 ApiStandard 的 Aspire 与运行时依赖，明确 MiniApi 兼容基线 |

| `Iter3-DependencyRefresh` | [PD0005-AspirePostgreSQL](./Iter3-DependencyRefresh/PD0005-AspirePostgreSQL.md) | DependencyManagement | in-progress | 升级 Aspire 和 MiniApi PostgreSQL |

| `Iter3-DependencyRefresh` | [PD0006-PostgreSQLOnly](./Iter3-DependencyRefresh/PD0006-PostgreSQLOnly.md) | DataAccess | complete | 两套模板统一使用 PostgreSQL |
| `Iter3-DependencyRefresh` | [PD0007-MiniApiNet11](./Iter3-DependencyRefresh/PD0007-MiniApiNet11.md) | DependencyManagement | in-progress | MiniApi 升级 .NET 11 和依赖 |

| `Iter4-Net11` | [PD0008-MiniApiNet11Aot](./Iter4-Net11/PD0008-MiniApiNet11Aot.md) | Compatibility | complete | 完善 MiniApi .NET 11 AOT 与运行行为 |
| `Iter5-MailKit5` | [PD0009-MailKit5Compatibility](./Iter5-MailKit5/PD0009-MailKit5Compatibility.md) | DependencyManagement | complete | 两套模板升级到 MailKit 5 并保持 SMTP 服务可构建 |
| `Iter6-MiniApiFrontend` | [PD0010-MiniApiFrontend](./Iter6-MiniApiFrontend/PD0010-MiniApiFrontend.md) | Frontend | complete | 修复 MiniApi Angular 前端的 Aspire API 代理与登录接口适配 |
| `Iter7-MiniApiDatabaseInitialization` | [PD0011-MiniApiDatabaseInitialization](./Iter7-MiniApiDatabaseInitialization/PD0011-MiniApiDatabaseInitialization.md) | DataAccess | complete | 修复 MiniApi 数据库初始化对同步查询的调用 |
| `Iter8-MiniApiDbSet` | [PD0012-MiniApiDbSet](./Iter8-MiniApiDbSet/PD0012-MiniApiDbSet.md) | DataAccess | in progress | 支持 Native AOT 下的 DbSet 自动属性 |

| `Iter9-AnnotatedEnums` | [PD0013-AnnotatedEnums](./Iter9-AnnotatedEnums/PD0013-AnnotatedEnums.md) | OpenAPI | in progress | 使用标准 schema 描述 MiniApi 枚举 |
| `Iter10-AuthenticationConfiguration` | [PD0014-AuthenticationConfiguration](./Iter10-AuthenticationConfiguration/PD0014-AuthenticationConfiguration.md) | Authentication | in progress | 根据 Authentication 有效配置注册多种认证并注入授权验证 |
| `Iter11-CodeFormatting` | [PD0015-CodeFormatting](./Iter11-CodeFormatting/PD0015-CodeFormatting.md) | Skill | done | 两个模板的 AI 工作流在编写、修改或生成 C# 后使用 `dotnet format` 格式化本次变更的文件。 |
| `Iter12-AuthenticationExtensions` | [PD0016-AuthenticationExtensions](./Iter12-AuthenticationExtensions/PD0016-AuthenticationExtensions.md) | Authentication | done | WebExtensions 统一注册认证。各方案支持独立开关，使用原生 Options 定制已注册方案。 |
| `Iter13-AngularMaterialIcons` | [PD0017-AngularMaterialIcons](./Iter13-AngularMaterialIcons/PD0017-AngularMaterialIcons.md) | Frontend | done | 修复两套 Angular 模板 Material Symbols 图标与列表、菜单文字的垂直对齐。 |

## 编号规则

- 迭代目录：`Iter<number>-<IterationName>`。
- 产品设计：`PD<4-digit>-<ModuleName>.md`。
- 计划任务：`PT<4-digit>-<ModuleName>.md`。
- 这些文档只保存在仓库根目录 `docs`，不进入模板内容。
