# PT0015 C# 代码格式化

两个模板的 AI 工作流在编写、修改或生成 C# 后使用 `dotnet format` 格式化本次变更的文件。

验收时检查两个模板的默认工作流、交付流程和 MiniApi 生成流程，确认 NuGet 包包含更新的 Skill，且不包含仓库维护文档。

已分别加载两个模板的 .editorconfig，在独立类库运行 dotnet format style --severity info --diagnostics IDE0022 和 dotnet format whitespace，确认表达式体转为带 return 的块体、单行块展开，两个示例均构建通过。
