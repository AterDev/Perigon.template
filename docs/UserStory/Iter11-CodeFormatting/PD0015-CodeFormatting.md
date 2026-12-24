# PD0015 C# 代码格式化

两个模板的 AI 工作流在编写、修改或生成 C# 后使用 `dotnet format` 格式化本次变更的文件。

AI 编写、修改或生成 C# 代码后，必须在构建和测试前执行 `dotnet format <解决方案或项目路径> --include <文件路径列表>`，用空格分隔本次新增和修改的 .cs 文件路径。检查格式化差异，不能仅用 `--verify-no-changes` 代替格式化。

两个模板的 perigon 和 delivery-loop 同步此要求，MiniApi 的生成流程保留后续空白和 IDE0011 检查。只读审查不写入文件。

两个模板的 C# 方法使用块体，左花括号按 Allman 风格换行，单行块展开。方法体规则 IDE0022 和格式规则 IDE0055 均设为建议。Lambda 表达式仍可使用 =>。
