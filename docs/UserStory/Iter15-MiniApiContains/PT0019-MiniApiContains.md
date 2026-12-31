# PT0019 MiniApi 集合筛选

- [x] 从 NuGet 还原 Perigon.PostgreSQL 0.4.4，并对齐迁移工具版本。
- [x] 构建 ApiService，打包、安装并生成新的 MiniApi 项目，验证本地工具能列出 InitialCreate。
- [x] 在临时 PostgreSQL 18 实例中用两条用户记录验证 List<Guid> 和 Guid[] 筛选。通过 ManagerBase 执行软删除和物理删除，确认每次只影响目标行且保留另一行。
