# PD0018 MiniApi 数据库迁移

实体映射影响 PostgreSQL 结构时，开发者必须用项目本地 Perigon.PostgreSQL.Tools 生成并提交迁移和模型快照。禁止手改产物、手动改库或改用 EF 迁移。ApiStandard 沿用原有 EF 流程。

ApiService 通过 IHostedService 在启动阶段等待 DefaultDbContext.MigrateAsync 完成，再执行种子数据和模块初始化。初始化失败时记录错误并中止启动，避免在结构不匹配时接收请求。服务账号需要相应 DDL 权限。

已有表且无迁移历史的数据库需要先备份并核对初始快照，使用 database baseline 登记一致的基线。部署前审查破坏性操作并准备恢复方案，旧版本遇到未知迁移时停止部署。
