# PureLayer v0.5.0 验证记录

本机 Windows 10 x64，系统构建 19045。测试全部在独立目录和合成样本/原始样本副本中执行。交付的 `PureLayer.exe`（发布于 GitHub Releases）为 171,008 字节（零第三方依赖单文件，含 9 帧多分辨率图标与 `app.manifest`），`/warn:4 /warnaserror+` 零警告编译。

## 构建与二进制核验

- `ProductName = PureLayer`，`ProductVersion = 0.5.0`，`FileVersion = 0.5.0.0`。
- 可执行文件嵌入清单已包含 `longPathAware` 与 `PerMonitorV2`。
- `artifacts/app.ico` 包含 9 帧 PNG-in-ICO 透明底图标（16 / 20 / 24 / 32 / 40 / 48 / 64 / 128 / 256，使用新版 Edge 风格蓝色玻璃叠片标志），并同步导出 `artifacts/brand/PureLayer-{16,24,32,48,128,256}.png`。
- 实机启动通过，窗口标题为 `PureLayer v0.5.0  ·  轻量级 PSD / PSB 元数据瘦身工具`（约 706 ms 就绪）。

## 核心与压力测试

运行命令：`powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1 -Stress`

| 样本 | 文件字节数 | 仅清理来源记录 | 加上 History | 复扫可删 | 峰值工作集 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 合成 PSD（两层嵌入） | 2,519 | 482 B | 660 B | 0 B | 22 MiB |
| 合成 PSB（两层嵌入） | 2,523 | 482 B | 660 B | 0 B | 23 MiB |
| Photoshop 生成的嵌套测试 PSB | 92,912 | 5,602 B | 7,184 B | 0 B | 25 MiB |
| 合成大段 XMP（压力样本） | 79,050,585 | 79,050,060 B | 79,050,118 B | 0 B | 25 MiB |

- 3 种保存方式 × 3 档校验组合、备份内容核对、同名冲突编号、异常样本拒绝、源文件变更拦截、递归去重、取消与临时文件清理、数组描述符、锁定文件与注入 IOException 均通过。
- 压力样本（约 79 MB）及输出已在测试结束后自动删除。

## 边界与平台测试（全部通过）

- XMP：自闭合属性含 `>`、默认命名空间最短 `<History/>`（10 B）、多 `rdf:Description` + `<?xpacket?>` + CR/CRLF、尾部 1 / 2 / 5,000 个连续 `0x00` 填充字节、Emoji + 多行属性 + 实体引用、`xmpMM:Pantry` 内同名元素不误删、空 `Description` 后置目标、`xmlns:ps` 直接声明在目标元素、多行起始标签、背靠背目标元素、注释与 CDATA 假标签、拒绝 UTF-16 / ISO-8859-1 / XXE DOCTYPE。
- PSB / PSD 二进制：2 条 `liFD` v8 记录及非对齐尾部、PSB `8BIMlnk3` 8 字节长度与 4 字节长度自适应探测、PSD 奇数长度 `LayerInfo` + 1 字节填充（单独以及后接全局蒙版与 `lnk2` 块）。
- 平台与文件系统：`Platform.IsLinkTag` 区分联接/符号链接/LX 符号链接与云占位符标签（`0x9000001A`）；`mklink /J` 目录联接跳过；`Batch.Find` 传入 `error = null` 不抛异常；**321 字符长路径**下的 `Find`、`Copy + Full`、`Backup + Basic` 均通过。

## 界面冒烟测试（v0.5.0 组件语义、字阶体系与细节精修）

- 初始窗体布局耗时约 887 ms，工作集约 57 MiB。
- 深色空白态验证 `add` 为 `Primary` 主按钮、`rescan`/`clear` 隐藏、`authorFooter` 双行可见（显示 `GPL-3.0`）且位于 `go` 按钮上方不重叠 -> 深浅双色拖放区与快捷磁贴及 `GitHub 仓库 ↗` 胶囊悬停截图 -> 导入 3 份样本（`2 / 3 (6.38%)`，`add` 退回 `Subtle` 描边按钮）-> 完整校验清理来源记录（`已完成 2`，`openDir` 显现，`authorFooter` 位于 `openDir` 上方不重叠）-> 开启 History（`1 / 3 (2.24%)`）-> 浅色主题截图 -> 完成剩余清理（`已完成 3`，3 份输出副本）-> 移除第 0 行实时更新 `已完成 2` -> `150% DPI`（`go.Height == 57`，`authorFooter` 位于 `openDir` 上方不重叠）-> 最小尺寸 `860×590`（`authorFooter` 自动隐藏避免与 `openDir` 重叠）-> 重扫恢复 `2 / 2` -> **29 文件批量（含 1 份损坏样本 `00_损坏的样本.psd` 与 28 份长文件名 PSB）**：`28 / 29 (7.73%)`，`SlimScroll` 显现 -> **Pivot 筛选测试**：切换 `异常` 标签可见行数为 `1`，恢复 `全部` 为 `29` -> **实时搜索测试**：输入 `"28_"` 可见行数为 `1`，清空恢复 `29` -> 滚到底部确认 `Rows[28]` 可见且 `Rows[0]` 滚出视野 -> 清空列表。
- 已高清目视复查全部 9 张截图：修复「写入后校验」截断（现宽 `110px` 配动态模式说明及全宽无下划线分段控件），修复「瘦身率」百分比与比例条间距及滚动条顶部表头底色一致性。
- 截图：[默认深色](docs/screenshots/empty.png) · [深色悬停](docs/screenshots/hover.png) · [浅色悬停](docs/screenshots/hover-light.png) · [队列](docs/screenshots/queue.png) · [开关开启](docs/screenshots/expanded.png) · [浅色主题](docs/screenshots/light.png) · [完成结果](docs/screenshots/result.png) · [批量29项](docs/screenshots/batch.png) · [滚动到底](docs/screenshots/scroll.png) · [最小尺寸](docs/screenshots/min.png) · [150% DPI](docs/screenshots/dpi150.png)。
- 本地测试报告：运行测试脚本后输出于 `artifacts/reports/check-report.txt` 与 `artifacts/reports/ui-report.txt`（UTF-8 无 BOM，无乱码）。

## 未验证与跳过项

- **锁定目录（拒绝列目录 ACL）**：因本机 `icacls.exe` 不可用（连 `/?` 都返回 `-1` 且无输出），未自动化验证该分支；相关拆分异常捕获逻辑已在 `src/Engine.cs` 中审阅。
- **3 GB 真实大文件测试**：本次未重跑（无本地副本）。
- **Windows 11 / Photoshop 实机打开编辑 / 其他设计软件 / 物理鼠标拖放 / 数字签名**：尚未验证。对唯一原件建议优先使用「另存副本」并开启「完整」校验。
