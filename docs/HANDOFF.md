# iPad 移植交接记录

## 当前进度（2026-11-04）

本文件记录实际执行状态。用户已批准 P0–P6 移植计划；本机许可已恢复，真实 Unity 导入和 C# 编译已通过，正在推进 P2。下方早期记录属于历史状态，以本节和最新检查点为准。
固定 Unity 2021.3.45f2 (88f88f591b2e)，不升级，不重写游戏。

新增最终目标：继续做到完整 IPA，加入热门、高好评创意工坊的离线内容，英文内容汉化，并可逐项自由开关。
工坊选品、来源/分发条件、依赖、IL2CPP 兼容性及存档开关语义需要逐项验证；尚未选定或下载任何模组。
不恢复 iOS 上的外部 DLL 动态加载。数据型内容离线打包；必要的代码型内容评估静态集成，不以一个空“模组管理”界面代替实际内容。

- 工作工程：`D:\Documents\深空当铺\ios-port`
- 只读基线：`D:\Documents\深空当铺\work\rip-project\ExportedProject`
- 原始压缩包和原 Windows 游戏保持不动。
- 已有 AquacultureHelper、MachineWineRack、StoreClientListStory 修复保留。
- 已有 24 个后处理 Shader、12 个 ComputeShader 恢复保留。
- 初始离线编译通过不代表 Unity 导入、Editor 或 iOS 编译通过。

## 阶段状态

| 阶段 | 状态 | 通过所需证据 |
| --- | --- | --- |
| P0 可恢复基线 | 基线及本机许可已确认；云端条件未齐 | 镜像可取得，仓库/额度确认 |
| P1 Unity 工程恢复 | 导入、真实 C# 编译、结构校验已确认；Burst 启动崩溃已修复 | iOS 平台编译仍随 P3/P5 验证 |
| P2 资源恢复 | 本地化 packed-bundle、23个剩余Shader恢复、字体和效果GPU检查、完整资源门禁已确认；阶段未通过 | 实际菜单/游戏场景视觉验收，Metal随P5/P6验证 |
| P3 平台与存档 | 未执行 | 平台隔离和保存/重启回归 |
| P4 触控 | 未执行 | 生产入口手势测试及触屏核心流程 |
| P5 CI / IPA | 未执行 | Actions 成功运行链接、IPA 检查 |
| P6 iPad 验收 | 未执行 | 目标设备与核心循环、存档和 20 分钟测试 |

## 外部条件（相互独立）

| 条件 | 状态 | 恢复条件 / 负责人 |
| --- | --- | --- |
| 本地 Unity 许可 | 已确认：登录后实际完成导入、编译和 Addressables 构建 | 无需再次登录；不代表 CI 容器许可已可用 |
| GameCI iOS 镜像 | Docker Hub 连接超时；标签未核实 | 网络恢复后检查 `unityci/editor:ubuntu-2021.3.45f2-ios-3`，不得擅自换版本 |
| 私有 GitHub 仓库、推送授权 | 待用户确认 | 拟用 `XZX317568/probably-stolen-ios`；未创建、未推送 |
| Actions 额度 | 待用户确认 | 首次云端运行前确认；不购买额度 |
| iPad 型号 / iPadOS / 安装工具 | 待用户提供 | 只用现有 TrollStore 或越狱/AppSync，不修改系统 |

## 构建路线与边界

Windows 恢复/自测 → Ubuntu 22.04 + GameCI v4 导出 Xcode → macOS 15 Intel + Xcode 16.2 编译打包。
云端正式构建仅手动触发。凭据只进 GitHub Secrets，不写进工程，不关闭 2FA。
只迁移核心包替代的程序集；DLL GUID/fileID 与资源脚本引用一起迁移。
触屏采用 `iOSPort.PortInput` 显式别名，不新增全局 Input 类型。

## 命令与证据

Unity：`D:\Documents\深空当铺\work\Unity2021\Editor\Unity.exe`

```powershell
& 'D:\Documents\深空当铺\work\Unity2021\Editor\Unity.exe' -batchmode -quit -nographics `
  -projectPath 'D:\Documents\深空当铺\ios-port' `
  -logFile 'D:\Documents\深空当铺\work\unity-license-check.log'
```

每次阶段推进后在下方追加实际改动、检查结果及下一条命令。未取得运行证据的项目不能记为通过。

## 2026-11-03 执行检查点：P0 / P1，少量可独立恢复的 P2 资源

### 已确认

- 本地基线提交：`9b0ae9c`（11,042 个文件）。没有创建或推送远端仓库。
- Unity 版本经实际启动确认；许可检查未通过，进程日志明确以返回码 1 退出。
- 官方包已下载并核对 package.json 的名称/版本，manifest 固定六项依赖。
- `tools/ScriptReferenceMigration` 读取 PE 类型元数据，按 Unity DLL MonoScript fileID 规则计算标识；
  用 Roslyn 解析包内完整类型声明，并读取真实 `.meta` GUID。先完整预检，再修改精确 `m_Script`。
- 450 个资源文件、6,300 处引用已迁移。逐文件与备份重放比对：只有脚本引用变化，其他序列化数据不变。
- 已隔离七个被包替代的 DLL/meta 对；另发现真实程序集身份冲突 `Unity.InternalAPIEngineBridge.013`，
  已单独备份隔离（没有指向它的资产对象引用）。未批量处理其他插件。
- 迁移安全测试通过：未知 fileID 导致整体失败且不改输入；正确类型迁移与复核通过。
- 当前所选包与剩余插件的程序集身份扫描无冲突，GUID 扫描无重复。此检查不替代 Unity 的完整类型/编译检查。
- `IOSProjectValidation.ValidateStructure`、`IOSBuildSetup.ValidateProject` 已实现；
  `BuildWindowsSmoke`、`BuildIOS` 的入口、固定设置与 Addressables 构建检查已实现，尚未运行。
- 旧 Editor 设置代码的反射/吞异常实现已替换为 Unity 2021.3 公开 API；不在 batch 方法中切平台。
- 原触控桥的 `UNITY_EDITOR` 分支新增离线编译检查，通过（0 错误、0 警告）。尚未接入游戏消费者，不能作为触屏可用证据。
- 四个 TMP Shader 已恢复为 TMP 3.0.6 原始源码，保留现有 Shader `.meta`；四个配套 include 带正式元数据。
  未修改已恢复的后处理 Shader / ComputeShader。占位 Shader 从 27 减为 **23**（18 EPOOutline + 5 自定义）。
- 本地化静态清点：**14 组、308 个 StringTable 资产（含副本）、28 个 SharedTableData**；
  中文 `Dialogue_zh` 和 `_0` 各 **2,448** 条，无重复 entry ID。尚未去重、未重建加载内容。

### 未通过 / 未执行

- **P0 未全通过**：许可无效；Docker Hub 超时；私有仓库/推送授权/额度待用户确认。
- **P1 未通过**：Unity 未完成导入和真实编译，package lock 未生成；208 个文件等待 Unity 生成缺失 `.meta`。
- 发现 **15 处脚本 GUID 无法在现有工程/所选包定位**：14 个损坏的本地化集合资产 + `Resources/GridlySettings.asset`。
  与旧说明不同，集合 GUID 是 `6315fadc4f9a36e58f91b9b759837147`，并不是当前运行时 Localization DLL GUID。
  不应把它们混入本次已成功的 6,300 处映射；没有捏造目标类型或静默删除它们。
- GridlySettings 只有导出资产头，游戏源码未找到 Gridly 调用；仍需确认资产引用关系后决定隔离，不引入联网服务。
- P2 的字体、23 个 Shader、本地化集合/Addressables、运行时视觉验证未完成。
- P3 平台行为/存档、P4 触屏生产接入、P5 双 job workflow/实跑、P6 真机均未完成。
- 当前旧 workflow 不可作为出包依据；已删除 tag 自动触发及过时的激活说明，只保留手动触发。
  构建指南已替换旧的激活、Mac 限制、全局 Input 和安装误导说明。

### 恢复路径与证据

- 原始工作基线：本地 Git `9b0ae9c`；不要用整树 reset 覆盖后续修改。
- 第一批 DLL/meta 和 450 份原资产备份：`D:\Documents\深空当铺\work\migration-backup-p1`。
- InternalBridge 原 DLL/meta：`D:\Documents\深空当铺\work\migration-backup-p1-internalbridge`。
- `docs/evidence/p1-script-migration.json`：每条旧/新引用、类型、包脚本位置。
- `docs/evidence/p1-migration-verification.json`：精确差异验证、程序集身份/GUID、缺少 meta 与 Shader 清单。
- `docs/evidence/project-inventory.json`：15 处失效 GUID、完整本地化数量与待恢复 Shader 清单。
- `docs/evidence/migration-tool-tests.json`、`touch-editor-offline-compile.log`：迁移安全测试和触控旧分支的编译证据。
- `docs/evidence/unity-license-check.txt`、`gameci-image-check.txt`：许可/镜像失败摘要。
- Unity 完整原日志：`D:\Documents\深空当铺\work\unity-license-check.log`（不提交包含机器标识的完整日志）。

### 下一条可执行命令

用户完成本机 Unity 正常激活后，运行：

```powershell
& 'D:\Documents\深空当铺\work\Unity2021\Editor\Unity.exe' -batchmode -quit -nographics `
  -projectPath 'D:\Documents\深空当铺\ios-port' `
  -executeMethod IOSProjectValidation.ValidateStructure `
  -logFile 'D:\Documents\深空当铺\work\unity-structure-validation.log'
```

先修真正的导入/编译错误，保存 Unity 生成的 lock 与 meta；不要再跑旧离线 Main 并称为 Unity 编译通过。
然后处理 14 个本地化集合的重建与 Gridly 的无引用证明，复跑结构验证。

不依赖许可的复核命令：

```powershell
Set-Location 'D:\Documents\深空当铺\ios-port'
& '..\work\tools\dotnet\dotnet.exe' run --project tools/ScriptReferenceMigration -- docs/evidence/migration-config.json --verify
& './tools/Inspect-Project.ps1' -MigrationConfig docs/evidence/migration-config.json
& '..\work\tools\dotnet\dotnet.exe' build tools/TouchCompileCheck `
  '-p:UnityManaged=D:\Documents\深空当铺\work\Unity2021\Editor\Data\Managed'
```

不要重新运行 `--apply`：迁移已应用，原 DLL 已隔离。`--verify` 使用现存备份和报告复核。

## 2026-11-03 Unity Hub 操作接续

- 用户要求代为操作 Unity Hub 设置。已从 Unity 官方版本化下载地址取得并安装 **Unity Hub 3.22.5 x64**，Authenticode 有效、发布者 Unity Technologies SF；安装返回码 0。
- 已打开 `C:\Program Files\Unity Hub\Unity Hub.exe`，进程窗口标题确认为 `Unity Hub 3.22.5`。
- 桌面操作组件无法连接 native pipe，重试/重置后仍失败；未操作登录、密码或验证码。
- Hub 自带 headless `editors --add` 未产生已注册编辑器；查询 `editors --installed --json` 返回空列表。不要将命令 exit 0 误认为关联成功。
- 当前需要用户在已打开的 Hub 中完成登录。许可激活和编辑器关联尚未确认；完成后先复核许可，再继续上方 Unity 导入命令。
- 本次没有升级或重装 Unity 2021.3.45f2，没有运行 CI，也没有修改游戏代码。

## 2026-11-03 登录后：真实导入、本地化与启动修复

### 已确认

- 用户完成登录后，固定 Unity 可以实际导入、编译并执行 Editor 入口。Hub 编辑器关联不再阻塞工作。
- 修复真实编译暴露的 `ModScanner` Cecil `Collection<T>` 冲突（改用类型推断，逻辑不变）、三个 Editor API/名称冲突，及批处理空场景恢复错误。
- 固定原六包，Unity 生成 lock/meta；原场景顺序保留。最终结构校验：**8,606 个脚本引用、67 个 prefab、2 场景，0 错误**。
- `Prepare-Localization.ps1` 先全文比对 **179 对副本**：154 StringTable、14 SharedTableData、11 Locale。所有内容等价后精确归并引用，原资产/meta 全备份。
- 发现 AssetRipper 给 SharedData 分配了新资产 GUID，但场景 `LocalizedString` 仍使用原集合 GUID；恢复资产中保存的原 GUID，并精确迁移对象引用。没有生成新的 key、条目 ID 或集合身份。
- 14 个空损坏集合和空 GridlySettings 已经资产 GUID/代码引用排查后隔离；使用官方 `CreateCollectionFromLooseTables` 重建完整集合，不创建新 SharedData。
- 本地化移至 `Assets/Localization`，注册原 LocalizationSettings，使用官方 Addressables 本地分组。旧 `StreamingAssets/aa` catalog/settings/Windows bundles 整体保存在备份中，不再参与新包。
- **14 集合、154 表、11 Locale** 内容构建成功。`Verify-LocalizationRecovery.ps1` 将全部 179 个现存资产与原文件全文比对，只有 SharedData 对象引用的计划内变化；中文 Dialogue **2,448** 条。
- `IOSLocalizationSmoke.Run` 使用 **Packed PlayMode** 和实际新 bundle，通过生产 `LocalizationSettings.StringDatabase` 按 GUID 加载全部表。比对 **53,574 条**文本、key、Smart 标记无差异；11 Locale 冷初始化、中英文选择及带 count 参数文本通过，0 错误。
- 测试明确检查加载对象不是 AssetDatabase 原对象，避免“测试了编辑器直接读源文件却以为 bundle 可用”。这是本地化 PlayMode 测试，不是游戏核心循环或视觉通过。

### 由真实失败引入的必要依赖调整

- 首次 PlayMode 在旧 `Unity.Burst.dll` 的 `CompileAsync` 原生调用中 SIGSEGV；调用方是导出的 Unity 2D Animation DLL 的 Burst 初始化器。只有运行时 DLL、没有匹配 Editor 编译器并不足以运行。
- 因此在原六包之外，**仅增加 `com.unity.burst 1.6.6`、其依赖 `com.unity.mathematics 1.2.6`**。Unity 版本不变，其他插件保留。
- 中途验证 1.8.18 能避免原生崩溃，但旧插件调用的 `CompileILPPMethod` 在该版直接抛 `NotImplementedException`；已撤销此版本，固定到真正实现旧入口的 1.6.6，实测无异常。不升级全部 2D/Collections 插件，也不吞掉初始化异常。
- 被官方包替代的七个 DLL/meta（Burst、Unsafe、四个 Cecil、Mathematics）在迁移工具中预检：**0 序列化引用、0 阻断**，隔离后校验 0 错误。无场景组件删除。
- 正式来源为 Unity registry，版本固定在 manifest/lock。全球 CDN 下载缓慢，本机通过 Unity 官方中国 CDN取得同版本包并填充标准 UPM 缓存；工程没有 `file:` 本机路径依赖，也没有修改包源码。
- 迁移验证工具现在跳过 Unity 不导入的包内隐藏目录（Burst `.Runtime` 带平台原生编译器），并按报告名输出验证文件，避免后续验证覆盖首批迁移证据。

### 证据与恢复

- `docs/evidence/unity-structure-validation.json`：真实结构验证。
- `docs/evidence/localization-preparation.json`：每对副本、原始/恢复 GUID、归并对象、备份位置。
- `docs/evidence/localization-content-preservation.json`：179 个完整资产内容保留验证。
- `docs/evidence/localization-recovery.json`：154 表逐表数量及标识。
- `docs/evidence/localization-playmode.json`：实际 bundle 加载及参数文本结果。
- `docs/evidence/burst-script-migration.json`、`burst-migration-verification.json`：七 DLL 安全隔离记录。
- `D:\Documents\深空当铺\work\localization-backup-p2`：本地化旧副本、空集合、Gridly 及旧 `aa` 内容。
- `D:\Documents\深空当铺\work\migration-backup-burst`：七 DLL/meta。
- 原始日志：`work/unity-localization-recovery-r1.log`（退出0）、`unity-localization-build-r1.log`（退出0）、`unity-localization-playmode-r2.log`（旧 Burst 原生崩溃）、`r3`（1.8.18 API不兼容）、`r4`（UPM下载停滞后终止本次自建进程）、`r5`（1.6.6，退出0）。完整日志含本机许可标识，不提交。

### 下一步与准确入口

继续 P2：恢复 **23 个占位 Shader（5 自定义 + 18 EPOOutline）**，重建有字体源的缺失图集并保持字形坐标/实际尺寸，实际打开主菜单/游戏检查画面。此前恢复的 24 后处理、12 ComputeShader、4 TMP Shader 保留。

下次需要重新检查本地化时（资源或依赖改变才重跑），先执行 `IOSLocalizationRecovery.BuildAndValidateContent`，再用独立批处理执行：

```powershell
$unity = 'D:\Documents\深空当铺\work\Unity2021\Editor\Unity.exe'
$log = 'D:\Documents\深空当铺\work\unity-localization-playmode-next.log'
$p = Start-Process $unity -WindowStyle Hidden -PassThru -ArgumentList @(
  '-batchmode', '-nographics', '-projectPath', '"D:\Documents\深空当铺\ios-port"',
  '-executeMethod', 'IOSLocalizationSmoke.Run', '-logFile', ('"' + $log + '"'))
$p.WaitForExit()
$p.ExitCode
```

PlayMode 入口不加 `-quit`，测试结束自动退出；其他同步验证入口加 `-quit`。不要重复执行已应用的 `Prepare-Localization.ps1 -Apply` 或脚本迁移 `--apply`。旧首批迁移报告是当时的有效证据，后续本地化已经搬迁/归并，不能再以旧路径重放并误报这些计划内变化。

**未通过 / 未执行：** 字体/画面、游戏核心流程、存档回归、触屏、iOS/Metal/IL2CPP、工坊内容与开关、CI实跑、IPA、iPad真机。外部条件只阻塞对应后期环节，继续本地工作。

## 2026-11-03 P2 自定义 Shader GPU 恢复

- 已恢复五个自定义 Shader，保持原 shader 名、属性和 meta/GUID：像素刮擦累积、遮罩揭示、UGUI 灰度、顾客剪影混合和面板 GrabPass 模糊。
- `IOSCustomShaderSmoke.Run` 在 Unity 2021.3.45f2 / Direct3D11 / RTX 5060 执行通过（退出0）。通过真实 `ScratchInput.DrawPixel` 检查四角、顶部起始坐标、累积保留、未刮区域、RevealAll/ResetScratch；实际材质验证灰度/透明度/裁剪/剪影；Camera.Render 验证真实 GrabPass 模糊而非手动贴图。
- 发现生产绘制只提交一个半屏三角形；笔刷顶点阶段扩成覆盖整个 RT 的三角形，四个象限均有 GPU 读回证据。
- 已人工查看 `docs/evidence/custom-shaders/contact-sheet.png`：局部刮开、灰度切换/裁剪、透明剪影和模糊均有对应可视变化。当前为隔离渲染测试，完整游戏视觉和 Metal 仍未执行。刮擦沟纹为依据属性重建，原版逐像素一致性未验证。
- 证据：`docs/evidence/custom-shaders/report.json`、同目录 PNG；原日志 `work/unity-custom-shaders-r1.log`。
- 准确命令：固定 Unity 带 `-batchmode -quit -force-d3d11 -projectPath <ios-port> -executeMethod IOSCustomShaderSmoke.Run -logFile <log>`。此 GPU 测试不可加 `-nographics`。
- 下一步：剩余18个 EPOOutline 占位 Shader、字体图集以及实际游戏画面。P2未整体通过。

## 2026-11-04 P2 EPOOutline 兼容恢复

- 剩余18个占位 Shader 已按原 `OutlineEffect`/`BlitUtility` 合约恢复，保留原路径、名称、属性和GUID。几何着色、cutout、深度/Stencil、扩张边界的实例化 blit、膨胀、五种模糊核、info buffer、最终合成与各类填充分别实现；不是统一纹理直通。
- 补正原 `SetupCutout` 的状态遗留：Sprite 分支重置 `_CutoutTexture_ST` 并关闭上一个 mesh 的 texture-array keyword。否则新的 shader 会使用前一个对象留下的采样方式/坐标。
- `IOSOutlineShaderSmoke.Run` 调用真实 `Outliner` → `OutlineEffect` → `BlitUtility`，实际Camera.Render：无描边基线、cutout与透明孔、物体内部Stencil保护、加厚、柔化、Interactable所用BlurShift=0信息缓冲、前/后深度颜色、填充不泄漏、点阵/条纹/Fresnel、障碍物遮挡、各质量/模糊分支通过，日志0错误。
- 证据：`docs/evidence/outline-shaders/report.json` 和同目录实际256×256 GPU输出。已查看柔化及前/后遮挡图像，边线没有覆盖物体内部，遮挡两侧颜色正确。
- 准确命令：固定Unity带 `-batchmode -quit -force-d3d11 -projectPath <ios-port> -executeMethod IOSOutlineShaderSmoke.Run -logFile <log>`。最终日志 `work/unity-outline-shaders-r4.log`，退出0。
- 这是依据现存C#恢复的兼容实现；没有原Shader源码的逐像素一致性证据。18个均通过导入/支持检查，生产主路径已GPU运行；原C#未实际调用的辅助pass、复杂场景交叠、iOS Metal及完整游戏画面仍待对应验收。
- 下一步：字体图集/源引用审计与恢复、实际菜单/游戏画面。不要因占位Shader已消除就宣布P2整体通过。

## 2026-11-04 P2 字体恢复与 Windows 自测包检查点

### 已确认

- Unity 读取全部 **33 个 TMP FontAsset**，发现 YujiBoku 和 LiberationSans fallback 缺图集；二者原字形/字符表均为空且现有 TTF 可用，已原位重连新 Alpha8 图集，保留原字体资产与材质GUID。
- YujiBoku 保持 **4096×4096**，fallback 保持 **512×512**。其他现有 **10 张动态图集**原被导入成BC7，已设置为可写Alpha8、关闭压缩/sRGB/mipmap，保留原4096尺寸、PNG和已有字形坐标；Windows/iPhone均有明确导入设置。
- 依据现有Font对象恢复源字体GUID及EditorRef，没有按文件名猜字体。没有字体源的静态资产不重烘焙。
- `fonts/preservation.json` 全文比较31份非空/静态字体的FaceInfo、GlyphTable、CharacterTable、AtlasTextures、Used/FreeGlyphRects；静态字体整文件未变。两份原空资产单独恢复。
- `IOSFontSmoke.Run` 通过真实FontLoader选取中英文各11种角色，使用实际资产及图集的内存克隆运行TMP，避免测试字符串写回源文件。中英文字、数字标点、粗体/颜色、动态增字、fallback、红色描边、RectMask2D通过。已查看三张PNG，英文字体测试长行裁出屏幕的问题已通过缩短测试文本修正，未调整游戏布局。
- `IOSBuildSetup.ValidateProject` 首次完整资源门禁通过：8,606脚本引用、67 prefab、2场景、0错误。字体检查已接入构建门禁。
- `IOSBuildSetup.BuildWindowsSmoke` **实际成功**，固定Unity、Windows x64、Mono。成品位于 `build/windows-smoke/ProbablyStolenSmoke.exe`；报告体积808,061,569字节，第二次构建38.64秒。成品app.info确认为 `ProbablyStolenPortTests / ProbablyStolen-WindowsSmoke`，原company/product已恢复。
- 未启动该exe。原SteamManager仍会尝试Steam初始化/RestartAppIfNecessary；先完成P3离线平台隔离及显式自测配置，再运行完整场景，不能把此包当可玩成品。

### 真实构建暴露的字体修复

- 第一次BuildPlayer成功，但TMP预构建清理将fallback的新Texture2D资产持久化为0×0，字体文件仍保留测试种子字形。已恢复该图集，并关闭两份恢复资产的 `m_ClearDynamicDataOnBuild`，其他现有字形不清空。
- Build入口增加机器可读构建报告和**构建后**字体门禁。第二次构建成功且字体门禁通过；退出后重新启动Unity运行 `IOSFontSmoke.Run` 也通过，确认不是仅存于旧编辑器内存。
- 第一次输出保存在 `build/windows-smoke-r1-before-font-build-fix`，不分发、不用它验收。最终候选为 `build/windows-smoke`。
- Unity在构建时写入显式Standalone API设置（等同原默认值）并关闭未绑定的UnityConnect总开关；不能据此声称游戏Analytics初始化调用已隔离。P3仍需查实际业务调用。

### 证据与恢复

- `docs/evidence/fonts/audit.json`、`recovery.json`、`preservation.json`、`validation.json`、`smoke.json`，以及 `roles-en.png` / `roles-zh-Hans.png` / `fallback-outline-clipping.png`。
- `docs/evidence/unity-project-validation-p2.json`、`windows-smoke-build.json`。
- 原字体/材质/PNG和meta备份：`D:\Documents\深空当铺\work\font-backup-p2`。当前本地Git另保留前述恢复检查点。
- 原日志：`work/unity-font-audit-r1.log`、`unity-font-recovery-r1.log`、`unity-font-recovery-r3.log`、`unity-font-smoke-r3.log`、`unity-font-smoke-after-build.log`、`unity-project-validation-p2-r1.log`、`unity-windows-smoke-r2.log`。完整日志不提交。
- 准确GPU命令：固定Unity带 `-batchmode -quit -force-d3d11 -projectPath <ios-port> -executeMethod IOSFontSmoke.Run -logFile <log>`。构建命令见IOS-BUILD.md，必须Start-Process并等待退出。

### 下一步（无需用户重复授权）

P2资源隔离测试已通过，**完整场景视觉仍未执行**。为安全进入实际菜单/游戏，下一步先落地P3所要求的Steam/Workshop/Analytics/动态DLL Mod隔离和显式Windows离线自测开关（不改变正常Windows原用法），再用独立存档域启动完整场景补齐P2视觉验收。
入口源码：`Assets/Scripts/Assembly-CSharp/SteamManager.cs`、`MainMenuUIController.cs`，以及实际Steam/Analytics/Mod调用消费者；必须先追完整调用链，不能只跳过SteamManager后留其他直接调用崩溃。
保留三个GPU测试入口与有效证据。无需再重跑无关本地化全量测试。修复改变资源内容时才重建对应Addressables。
P3存档回归、P4触控、离线工坊内容、P5云端/IPA、P6真机均未通过；用户设备、私有仓库授权/额度仍是对应后期环节的外部条件。
