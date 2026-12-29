# PD0017：Angular Material 图标垂直对齐

## 背景

两套前端模板通过 `@fontsource/material-symbols-outlined` 提供图标字体。该包只注册 `@font-face`，自定义 `.material-symbols-outlined` 样式若未指定字号，字形会继承列表或菜单文字字号，导致 `mat-icon` 的 24×24px 外盒与字形高度不一致，图标视觉上偏上。

## 目标

- ApiStandard 和 MiniApi 的 `.material-symbols-outlined` 均固定使用 24px 字号，与 Angular Material 图标外盒保持一致。
- 列表和菜单中的图标与相邻文字保持视觉上的垂直居中。

## 验收标准

- 两套模板的 `src/styles.scss` 为 `.material-symbols-outlined` 声明 `font-size: 24px`。
- 图标不会因为继承列表 16px 或菜单 14px 的文字字号而缩小并偏移。
