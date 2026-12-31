# PureLayer v0.5.0

**轻量级 PSD / PSB 元数据瘦身工具**  
Lightweight XMP cleaner for PSD and PSB files.

PureLayer 直接清理源文件中冗余的 XMP 记录，无需打开 Photoshop。只需前往 [Releases](https://github.com/Lifezy/purelayer/releases/latest) 下载单个 `PureLayer.exe` 文件。面向 Windows 10 / 11 x64，使用系统自带的 .NET Framework 和 Windows Forms，无需网络连接或管理员权限。当前构建未签名。

采用 **Microsoft Edge (Fluent 2)** 双栏工作台设计语言：Mica 冷蓝灰 / 炭灰石板底框、左侧设置与遥测卡片栈、右侧悬浮内容岛（Pivot 筛选标签 + 胶囊搜索框 + Fluent 文件列表 + WinUI 3 InfoBar 详情条），默认跟随系统深浅色并同步 Win10/11 沉浸式标题栏与圆角。

![PureLayer 深色工作台](docs/screenshots/batch.png)

![PureLayer 浅色工作台](docs/screenshots/light.png)

## 界面与工作流

1. **左栏设置与空间概览**（`252px` 宽栏，分组标题外置于 `ShellBg` 底框，卡片仅包裹数据与交互控件）：
   - **空间概览**：固定数字指标卡（空态为 `0 B` + `待导入` 胶囊），加载与完成后实时展示预计/累计释放空间、缩减率胶囊（`-6.38%` / `-5.62%`）与带凹槽轨道的比例条；扫描与清理时自动切换为动态进度条。
   - **保存方式**：原生 Fluent 2 **单选按钮**（`另存副本` 推荐 / `备份后替换` `.bak` / `直接替换` 琥珀警示色覆盖），右侧标签统一等宽右对齐。
   - **清理与校验**：双行设置卡片——上行「清理操作摘要」配标准 Fluent 2 `40×20` 胶囊开关，下行「写入后校验」右侧同步显示模式说明（`不复检 · 最快` / `复扫文件结构` / `逐字节完整比对`）并配全宽三段式胶囊切换控件（`关闭` / `基础` / `完整`）。
   - **底部主操作区**：全宽「开始清理 / 取消任务」主按钮；存在输出时自动浮现「打开『瘦身副本』目录」按钮。
   - **底部作者与开源链接页脚**：无边框沉底双行页脚（`作者 PaceSpace` / `GPL-3.0` 与 `GitHub 仓库 ↗ · 问题反馈 ↗`），与外置分组标题视觉共轴；窗口高度缩紧时自动切换为单行紧凑模式或隐藏以防重叠；悬停显示 Edge 风格胶囊高亮与完整地址提示，右键支持打开仓库、提交反馈或复制仓库地址。
2. **右侧悬浮内容岛**：
   - **空白拖放区**：柔和内凹拖放井配「PSD 图层卡 → 分离 `<XMP/>` 标签」矢量插画，悬停时亮起冰蓝渐变与 Edge 蓝描边，下方提供 `[选择文件 Ctrl+O]` 与 `[选择文件夹 Ctrl+Shift+O]` 两块快捷操作磁贴。
   - **Pivot 筛选标签与实时搜索**：`全部`、`可清理`、`已完成`、`异常` 实时计数（异常标签存在错误时自动标红），右侧圆角胶囊搜索框支持按文件名即时过滤（`Ctrl+F` 聚焦，`Esc` 清空）。
   - **Fluent 文件列表**：选中行左侧带 `3px` 蓝色竖向指示条；`PSD`（钴蓝）/ `PSB`（紫罗兰）格式微标；仅在多目录或重名时附加父目录名；「瘦身率」列带细圆角蓝色比例条（窄窗自动收起）；语义圆点状态胶囊；深浅自适应自绘细滚动条（支持滚轮、点击轨道跳转、拖动滑块）。
   - **底部 InfoBar 详情条**：悬停或选中行时立即显示完整路径、文档/XMP 统计、输出/备份路径或红色错误详情。

## 快捷键与右键菜单

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl+O` | 添加文件 |
| `Ctrl+Shift+O` | 添加文件夹 |
| `Ctrl+F` | 聚焦文件名筛选搜索框 |
| `Ctrl+T` | 切换深色 / 浅色主题 |
| `F5` / `Ctrl+R` | 原地重新扫描列表 |
| `Space` | 批量切换选中行的勾选状态 |
| `Delete` | 从列表移除选中行（不删除磁盘文件） |
| `Enter` | 在资源管理器中定位当前文件 |
| `Ctrl+C` | 复制选中项完整路径 |
| `Ctrl+Enter` | 开始清理 |
| `Esc` | 清空搜索词，或安全取消当前任务 |

右键菜单支持：在资源管理器中定位、打开输出文件夹、复制完整路径、切换勾选状态、重新扫描选中项、从列表移除。

## 保存、校验与支持范围

- **另存副本（默认）** 保留原件，输出到「瘦身副本」子目录并保留层级结构。
- **备份后替换** 在原件同目录保留 `.bak` 备份，再原子替换原件。
- **直接替换** 不留备份。两种替换方式均弹窗确认。
- **校验默认关闭**。「基础」复扫输出结构与目标字段；「完整」对照源文件与修改计划逐字节校验。
- 支持超过 260 字符长路径，兼容 OneDrive 等云盘同步目录（仅跳过真正的符号链接与目录联接）。
- 支持标准 UTF-8 XMP、递归内嵌 PSD/PSB、PSB `8BIMlnk3` 4/8 字节长度自适应探测、奇数长度 `LayerInfo` 兼容及尾部连续 `0x00` 剥离。

开发测试结果与未验证项目见 [TESTS.md](TESTS.md)，版本变更见 [CHANGELOG.md](CHANGELOG.md)。

作者：**PaceSpace** · 开源仓库：[https://github.com/Lifezy/purelayer](https://github.com/Lifezy/purelayer) · 开源协议：[`GPL-3.0-only`](LICENSE)

基于 [PurePSD](https://github.com/Lifezy/purepsd) 核心解析与裁剪引擎演进而来，同样遵循 GNU General Public License v3.0 only。

## 源码、构建与测试

- **构建**：运行 `.\build.ps1`（`/warn:4 /warnaserror+`，嵌入 9 帧多分辨率图标与 `src/app.manifest`，同步导出透明背景 PNG 图标集到 `artifacts/brand/`，只在 `dist/` 下输出单个 `PureLayer.exe`）。
- **测试**：全 C# 生成样本与自动化验证，无需 Python：

~~~powershell
powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1 [-Stress]
~~~

源码结构：

- `src/Art.cs` Edge Fluent 2 双主题色板、玻璃叠片品牌标志、`<XMP/>` 分离插画、矢量图标、Fluent 开关与复选框绘制。
- `src/Controls.cs` 自绘 Fluent 2 控件库（`FluentButton`、`TelemetryCard`、`SaveModeCard`、`ScopeCard`、`PivotSearchBar`、`EdgeDropZone`、`InfoBarStrip`、`SlimScroll`、`Grid`、`AuthorFooter`）。
- `src/Window.cs` 双栏工作台布局、Pivot 筛选与实时搜索、右键菜单、快捷键、原地重扫与 Per-Monitor DPI v2 缩放。
- `src/Platform.cs` 长路径开关、重解析点标签识别、系统深色模式检测与 DWM 沉浸式标题栏/圆角。
- `src/Reader.cs` / `src/Xmp.cs` / `src/Engine.cs` PSD/PSB 大端解析、流式 XMP 裁剪、分块写入校验与原子发布。
