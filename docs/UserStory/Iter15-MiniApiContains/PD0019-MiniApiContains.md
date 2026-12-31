# PD0019 MiniApi 集合筛选

MiniApi 的 ManagerBase.DeleteOrUpdateAsync 将传入的标识集合物化为 List<Guid>。批量软删除与物理删除均依赖 idsList.Contains(entity.Id) 的 SQL 翻译。

将 Perigon.PostgreSQL 升级到 0.4.4，保留现有查询和数组支持。同步升级项目本地 Perigon.PostgreSQL.Tools，避免旧工具在加载新版运行库时无法识别 DefaultDbContext。实体结构不变，无需生成新迁移。ApiStandard 使用 EF Core，不受影响。
