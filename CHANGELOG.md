# Changelog

## PureLayer 0.5.0（组件语义升级、字阶收敛与细节打磨）

全面梳理左栏宽度、控件语义、文字截断与字阶节奏，为开源发布做最终 UI 打磨（`src/Art.cs`、`src/Controls.cs`、`src/Window.cs`、`tests/UiSmoke.cs`）：

1. **彻底修复「写入后校验」截断与分段控件拥挤**：
   - 左栏由 `228px` 加宽至 `252px`（默认窗体 `1020×640`，最小尺寸 `860×590`）。
   - `ScopeCard`（`252×118`）重构下行布局：左侧「写入后校验」拥有充足宽度，右侧同步展示当前模式简短说明（`不复检 · 最快` / `复扫文件结构` / `逐字节完整比对`）；下方改为全宽三段式控件 `[关闭 | 基础 | 完整]`，去掉易贴字的底部蓝线，改用立体浮起滑块表达选中态。
2. **语义更准确的 Fluent 2 控件**：
   - `SaveModeCard`（`252×106`）将竖向导航条升级为原生 **Fluent 2 单选圆钮**（`Art.DrawFluentRadio`），语义清晰表达互斥选项；右侧标签统一 `40×18`。
   - `TelemetryCard`（`252×78`）统一为数字指标卡（空态固定 `0 B` + 右侧 `待导入` 胶囊，有数据时显示 `-6.38%` / `-5.62%` 胶囊），避免中英文切换跳动；进度条槽底增加凹槽填充与细边框增强可见性。
   - `PivotSearchBar` 搜索框默认展示 `Ctrl+F` 键帽徽标（与空白态 `Ctrl+O` 风格统一），未激活且计数为 `0` 的标签淡化弱显。
   - 空态「添加文件夹」改为一致的描边次级按钮（`ButtonKind.Subtle`）。
3. **收敛字阶体系与表格质感**：
   - 统一为 5 级字阶（`24 / 16.5 / 12.5 / 11.5 / 10.5`），收敛空态大标题为稳重的 `16.5px Bold`，表头增加轻盈底色与底线（同步适配 `SlimScroll` 顶部表头底色）。
   - 「瘦身率」列改为感知比例条（`pow(rate, 0.6)`）并加宽列宽至 `116px`、文本预留槽 `52px`，确保 `19.13%` 等长数字与比例条之间有舒适间距。
   - 页脚协议标签更新为 **`GPL-3.0`**（用户已确认采用 `GPL-3.0-only`）。

## PureLayer 0.4.3（外置分组标题、层级拉开与双层光学对齐）

针对左栏卡片标题拥挤、层级弱与视觉偏移问题重构左栏分组结构（`src/Controls.cs`、`src/Window.cs`、`tests/UiSmoke.cs`）：

1. **分组标题外置（Fluent 2 / Windows 11 设置页架构）**：
   - 将「空间概览（忙碌时为蓝点 • 正在执行）」「保存方式」「清理与校验」移出卡片内部，绘制在 `ShellBg` 底框卡片上方（`Window.OnPaint`），卡片仅包裹实时数据与交互控件。
2. **拉开呼吸感与组间亲密性**：
   - 确立组间距 `13px`、标题到卡片顶边 `6px`、卡片内上下留白 `7–11px`（标题文字到卡片文字净距 `15–17px`）。
   - `ScopeCard` 重构为双行等权横向设置项：上行「清理操作摘要 + 副文案」配开关，下行「写入后校验」配右侧 `128×26` 三段式控件 `[关闭 | 基础 | 完整]`。
3. **强化字号、字重与颜色层级**：
   - 外置分组标题降为 `11.5px Regular` 弱化冷灰（深色 `#848EA0` / 浅色 `#647082`）。
   - `TelemetryCard` 主数值升至 `24px Segoe UI Bold`（空态文字 `17px`）。
   - 卡片选项与设置标题统一升至 `13px`，未选选项提亮为清晰可读的 `#D6DCE6`（浅色 `#2E3540`），与外置标题形成鲜明主次反差。
4. **双层光学对齐（消除 GDI `TextRenderer` 左 overhang 偏移）**：
   - 外层 `ShellBg` 轴线：调整 `Art.Mark` 绘制位置（`x=12, size=30`）使其可见玻璃左缘落在 `16.2px` 与卡片外边齐平；外置标题与 `AuthorFooter`（`x=13, w=234`, 内缩 `5px`）共同对齐在 `18..242px`。
   - 内层 `CardBg` 轴线：三张卡片文本全部启用 `TextFormatFlags.NoPadding` 并为 `TelemetryCard` 大字号主标题做 `-1px` 字距光学补偿，`等待添加文件`、`支持拖拽...`、进度条、`另存副本 / 备份后替换 / 直接替换`、`清理操作摘要`、`同时移除...`、分隔线与 `写入后校验` 严格落于同一铅垂线。
   - `SaveModeCard` 选中蓝条贴近高亮左侧 `0.5px`，与选项文字拉开 `5.5px` 呼吸缝隙；`MinimumSize` 调为 `820×558` 保证最小高度留白充足。

## PureLayer 0.4.2（遵循四大设计原则精修排版与视觉层次）

遵循**对比（Contrast）、亲密性（Proximity）、重复（Repetition）、对齐（Alignment）**四大原则系统修正 `v0.4.1` 12 处排版与细节瑕疵（`src/Controls.cs`、`src/Window.cs`、`tests/UiSmoke.cs`）：

1. **对齐（Alignment）**：
   - 统一窗口外边距为左 `16px` / 右 `16px` / 顶 `50px` / 底 `14px`，栏间距 `12px`；左栏与右岛底边齐平于 `h-14`。
   - 建立贯穿左栏的 `14px` 左内轴线与 `Width-14px` 右内轴线：`TelemetryCard`、`SaveModeCard`（去除选项文字多余缩进，直接与「保存方式」齐平）、`ScopeCard`（统一 `14px` 内边距）与 `AuthorFooter`（顶线、作者行与 `GitHub` 图标左缘）全部共轴。
   - 修复表格表头与数据行复选框 `1px` 偏移（统一居中于 `44px` 列宽），`PivotSearchBar` 首项文本与 `InfoBarStrip` 图标同轴对齐；`PSD/PSB` 微标与「文件名」表头齐平于 `cell.Left+6`。
   - `PivotSearchBar` 改为按粗体度量标签宽度并把选中蓝条居中于文字+计数胶囊整体下方；状态胶囊改用 `NoPadding` 测量，消除右侧多余留白。
2. **亲密性（Proximity）**：
   - 顶栏版本号与副标题改用居中的 `1px` 竖向分隔线（两侧各 `12px`）；右上角工具按钮按功能分组插入竖向分隔线（`[+ 添加文件] 文件夹 | 重扫 清空 | ☀/☾`）。
   - `TelemetryCard` 高度增至 `90px` 拉开副文案与进度条间距；`ScopeCard` 增至 `125px` 补充顶部标题「清理与校验」，分隔线居中并让「写入后校验」紧贴分段控件。
   - 加宽「瘦身率」右内边距（`16px`）与「状态」左内边距（`12px`）形成 `28px` 列沟，彻底消除表头拥挤；微型比例条收窄至 `26px` 贴近百分比列；精调空态插画、标题、副标题与双快捷磁贴的垂直分组节奏。
3. **对比（Contrast）**：
   - 强化四级字阶：`TelemetryCard` 主数值升至 `23px Segoe UI Semibold`，卡片眉题与表头提亮为 `TextSecondary`（表头 `36px` / 行高 `42px`），「预计减少」保持主题蓝粗体、「瘦身率」主色常规、「原始大小」次色常规。
   - 队列有文件时，`+ 添加文件` 使用 `ButtonKind.Subtle` 描边次级按钮，与 `文件夹 / 重扫 / 清空` 纯工具按钮形成明确层级对比。
   - 细化 `EdgeDropZone` 悬停对比：仅在拖拽文件进入时点亮全框蓝边与蓝字标题，悬停快捷磁贴时焦点集中于当前磁贴。
   - 为 `PSD/PSB` 微标与状态胶囊增加细腻的 `1px` 同色系半透描边，在深浅选中行上依然轮廓分明。
4. **重复（Repetition）**：
   - 三张左栏卡片统一圆角（`8px`）、内边距（`14px`）、眉题位置（`y=9`、`11px` Bold：`空间概览 / 保存方式 / 清理与校验`）与 `8px` 卡片间距；`SaveModeCard` 右侧标签统一等宽（`38×18`）。

## PureLayer 0.4.1（左栏双行沉底作者与开源链接页脚）

1. **新增矢量图标**（`src/Art.cs`）
   - `Glyph` 新增 `CodeBranch` 与 `ExternalLink` 矢量图标，保持 `Art.cs` 独立自包含以兼容图标构建。
2. **新增 `AuthorFooter` 控件**（`src/Controls.cs`）
   - 采用无边框、低对比度沉底双行设计融入左侧 Mica 底框：第一行展示 `作者 PaceSpace` 与 `开源项目`（暂不硬编码未定的开源协议）；第二行提供 `GitHub 仓库 ↗` 与 `问题反馈 ↗` 两个交互胶囊链接，悬停高亮为 Edge 主题色。
   - 支持窗口垂直高度响应式降级：空间充足显示完整双行（`46px`），高度较紧自动折叠为单行紧凑模式（`22px`），最小尺寸同时显示输出目录按钮时自动隐藏避免重叠。
3. **元数据、外部链接与右键菜单**（`src/Window.cs`）
   - 集中配置 `Product.Author`、`Product.LicenseLabel`、`Product.RepoUrl`（`https://github.com/Lifezy/purelayer`）与 `Product.IssuesUrl`，同步写入程序集 `AssemblyCompany` / `AssemblyCopyright`。
   - 悬停动态更新链接 `ToolTip`，支持点击打开 HTTPS 链接及右键菜单（打开仓库、提交反馈、复制仓库地址）。
4. **测试与文档更新**（`tests/UiSmoke.cs`、`README.md`、`TESTS.md`）
   - 增加空态、`openDir` 显现、`150% DPI`、`MinimumSize` 下页脚可见性与零重叠断言，并在深浅悬停截图中同步覆盖 `GitHub 仓库 ↗` 悬停态。

## PureLayer 0.4.0（Microsoft Edge / Fluent 2 全新架构重构）

核心引擎（`Reader.cs`、`Xmp.cs`、`Engine.cs`、`Platform.cs`）保持不变，全面重构视觉架构与交互细节以彻底脱离 PurePSD 外观：

1. **全新双栏工作台布局**（`src/Window.cs`、`src/Controls.cs`）
   - 改为 `edge://settings` / `edge://downloads` 式 Mica 底框 + 左侧固定设置/遥测栏（`228px`）+ 右侧悬浮圆角内容岛，单屏可多展示 3–4 行文件。
2. **纯正 Microsoft Edge 配色令牌与全新品牌图标**（`src/Art.cs`）
   - 全面切换为 Edge 钴蓝/天青 + 云母冷灰（浅色）/ 炭灰石板（深色）双主题与 Fluent 2 顶部微高光/底部立体加深边框；无绿色虚线框与绿卡残留。
   - 重绘三层半透蓝色玻璃棱镜图标 `Art.Mark`，重绘 PSD 图层卡 → 分离 `<XMP/>` 标签空状态矢量插画 `Art.BuildHero`。
3. **全新 Fluent 2 复合控件库**（`src/Controls.cs`）
   - `FluentButton`（`Toolbar` / `Subtle` / `Primary` / `Danger`）、`TelemetryCard`（大号体积数字与进度条）、`SaveModeCard`（带 `3px` 蓝色竖向指示条与 `推荐/.bak/覆盖` 标签）、`ScopeCard`（标准 `40×20` Fluent 胶囊开关 + 底部蓝条分段校验）、`PivotSearchBar`（`全部 / 可清理 / 已完成 / 异常` 实时计数标签 + 原生 `EM_SETCUEBANNER` 水印胶囊搜索框）、`EdgeDropZone`（双快捷操作磁贴）、`InfoBarStrip`（WinUI 3 语义状态详情条）。
4. **表格细节、筛选搜索联动与自绘滚动条**（`src/Window.cs`、`src/Controls.cs`）
   - 选中行左侧增加 `3px` Edge 蓝竖向指示条；`PSD` 钴蓝 / `PSB` 紫罗兰微标；语义圆点状态胶囊（修复首轮测量 `NoPadding` 导致的省略截断）。
   - `SlimScroll` 与 `Grid` 全面适配行级 `Visible` 筛选后的索引映射，支持 `Ctrl+F` 实时过滤、`Esc` 清空与 Pivot 标签一键筛选。
5. **细节打磨（首轮截图复核后修复）**
   - 统一状态胶囊与 `推荐/.bak/覆盖` 标签的文本测量与绘制标志，消除截断与拥挤；
   - 加宽空态快捷磁贴至 `202×40` 避免 `"选择文件夹"` 与 `"Ctrl+Shift+O"` 紧贴；
   - 搜索框改用 Win32 `EM_SETCUEBANNER` 原生水印保证深浅色与聚焦态均清晰可见；
   - `TelemetryCard` 空态长文本自动降号为 `16px` 增强层次感；`ScopeCard` 分段选中态弱化外框突出底部 Edge 蓝条。

## PureLayer 0.3.0（融合 PurePSD 亮点、悬停渐变与自绘细滚动条）

1. 空白拖放区单层卡片与青薄荷渐变悬停反馈。
2. 深浅双色扇形叠放文档插画。
3. 空列表自动隐藏 `重扫`/`清空`，`+ 添加文件` 提升为主按钮。
4. `✦ 开始清理` / `✕ 取消` 与「直接替换」警示色。
5. `PSD` / `PSB` 双色格式微标与智能父目录消歧。
6. 「瘦身率」微型比例条与窄窗自适应列宽。
7. 自绘细滚动条 `SlimScroll` 与 29 文件批量滚动测试。

## PureLayer 0.2.0（BrimDeck 风格交互与 UI 升级）

1. 双主题与 Win10/11 DWM 沉浸式标题栏/圆角。
2. 平铺化自绘控制栏（分段胶囊、胶囊开关、矢量图标按钮）。
3. 全自绘表格、实时详情栏与深浅色右键菜单。
4. 一键重扫、打开目录、进度导轨与全套键盘快捷键。

## PureLayer 0.1.0（基于 PurePSD 0.1.0 审计修复）

1. 修复 OneDrive 等云盘目录 `ReparsePoint` 误跳过与异常连带丢失（`src/Platform.cs`、`src/Engine.cs`）。
2. 添加 `app.manifest`，启用 `longPathAware`（实测 321 字符长路径）与 `PerMonitorV2` DPI 动态缩放。
3. PSB `8BIMlnk3` 等非 `LongKeys` 块的 4/8 字节长度自适应探测（`src/Reader.cs`）。
4. 兼容奇数长度 `LayerInfo` 填充与 XMP 尾部连续 `0x00` 剥离（`src/Reader.cs`、`src/Xmp.cs`）。
5. 实时聚合 UI 完成计数、`Batch.Find` 回调判空、资源释放、9 帧多分辨率图标、全 C# 测试套件与 `/warn:4 /warnaserror+` 零警告构建。
