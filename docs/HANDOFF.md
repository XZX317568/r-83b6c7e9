# iOS 移植交接记录

## 当前进度（2026-11-22）：iPhone + iPad 通用 build13

**当前产品为 100-Rev16 / 0.46.0 build13（iPhone+iPad 通用）**，`BUILD_MARK=20261122-iphone-1`。用户要求把最新 Rev16 移植版适配苹果手机和 iPhone Duo，并交付 IPA；本批已完成手机小屏布局、通用导出和 Devin Mac Free 编译。

- 交付：`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-iphone-1/ProbablyStolen-iPhone-build13-unsigned.ipa`，**250,693,840 字节**。`UIDeviceFamily=[1,2]`，两族左右横屏，minOS 12.0，13 个本地 Addressables bundle，ARM64/Metal/IL2CPP，ad-hoc 签名，无 Apple 开发者签名。
- 小屏方案：默认全景；「背包 / 柜台 / 交易」进入安全区工作区。背包优先完整可见，柜台进入时临时不透明，交易由真实谈判自动聚焦并保留商品行、合计、确认按钮。底部工具栏 44pt，Duo 内屏按 iPhone idiom 判定，折叠/展开轮询视口并还原。
- 手机 smoke：1704×786@2、1334×750@2、1356×932@2、Duo 内屏代理 1335×939@1.5 四个视口全部通过；真实触摸打开背包/柜台/交易，真实物品 raycast、44pt 安全区、交易行和展开还原均通过。证据：`docs/evidence/iphone-phone-r14/phone-layout/`（截图、`phone-layout.json`、`runtime.json`）。
- 通用导出：本机 Unity 2021.3.45f2 用英文联接 `D:/Documents/ps-ios-rev16` 导出；13 bundles，iPhone/iPad 两套 LaunchScreen。中文项目路径会在 IL2CPP 阶段触发 `UNITYC~1.CPP already exists`，已改为英文联接。
- Devin Mac：Free 模型，Xcode 26.6 / SDK 26.5，Release/iphoneos/arm64、`-jobs 4`、无开发者签名，`BUILD SUCCEEDED`，无需兼容补丁；打包校验由通用版 `ios_artifact.py` 完成。
- 源码提交：`661aefb`（手机移植与通用构建支持；IPA 从该工作树导出）。Devin 报告里的 `504263f7` 只是 Mac 仓库旧 HEAD，不是手机移植提交。
- IPA 本机复核：ZIP/plist、`UIDeviceFamily=[1,2]`、两族横屏、两个 ARM64 Mach-O、13 bundles、无 provisioning profile/Windows bundle、`BUILD_MARK=20261122-iphone-1`。证据：`docs/evidence/iphone-ipa/ipa-check.json`、`ipa-validation.json`、`iphone-build13-build-evidence.zip`。
- 7 个静态模组、海森堡署名、首次说明、`portNoticeAcceptedVersion` 和存档身份保持不变；另外 179 个模组 ID 仍未移植，不计入本次交付。
- **未执行**：真实 iPhone / iPhone Duo / iPad 的 build13 安装、硬件触屏、折叠展开、后台恢复和连续 20 分钟游玩；Windows smoke 不能替代 iOS Metal 和真实安全区验收。
- 下一步（用户）：备份现有 LiveContainer 数据，导入 build13 IPA 替换现有游戏，先核对启动、原存档、背包/柜台/交易和 7 个模组开关；再在 Duo 上折叠/展开测试一次。

## 上一版：iPad-only build12（2026-11-21）

**当前批次已获授权：用户要求用项目里的最新更新升级移植版，明确交付 IPA，并允许必要编译及指定 Devin macOS 云端。云端保持 Free，辅助代理使用 SWE-2 的最低可用 medium 档；不购买额度，不公开发布。**

当前产品为 **100-Rev16 / 0.46.0 build12**，`BUILD_MARK=20261121-rev16-1`，源码提交 `504263f7472ed50c7f61d34ae95d3013a3bd7c53` 已推送私有仓库。**IPA 已编译、下载并通过本机核验**：`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-rev16-1/ProbablyStolen-Rev16-build12-unsigned.ipa`，250,659,636 字节。Unity iOS/IL2CPP 导出和 Xcode 26.6 设备版编译成功，13 个 Addressables bundle 齐全，无需 Xcode 兼容补丁。更新内容和逐项证据见 [Rev16 更新记录](REV16-UPDATE.md)。

工坊现有七项实际内容，分别开关并保存选择：物品详情、智能排列、对话框下移、议价面板移到左侧、声望增加显示、物品名称常显、交易显示增强。用户压缩包另有 179 个模组 ID 尚未移植；盘点在 `../work/update-v100/mod-inventory.md`。iOS 使用静态编译内容，不加载外部 DLL。

保留海森堡署名、首次移植说明及确认键 `portNoticeAcceptedVersion`，存档身份仍是 `Questing Goose Studio / Probably Stolen`。旧 Rev6 存档在 Rev16 中读取、原字段保留及新增剧情字段默认值已核对；Rev16 触屏营业日保存和冷重启通过。build12 尚未在 iPad 上安装或游玩，旧 build6 的真机反馈仅对应当时版本。

旧 IPA 位于 `D:/Documents/深空当铺/build-delivery/`：`workshop-0.46.0-6`、`heisenberg-0.46.0-8`、`modfix-0.46.0-11`。更新前按 [安装说明](IPAD-INSTALL.md) 备份现有容器数据；回退旧游戏时使用更新前备份，不把新剧情存档的向下兼容视为已验证。

- 工作工程：`D:\Documents\深空当铺\ios-port`
- 只读基线：`D:\Documents\深空当铺\work\rip-project\ExportedProject`
- 原始压缩包和原 Windows 游戏保持不动。
- 已有 AquacultureHelper、MachineWineRack、StoreClientListStory 修复保留。
- 已有 24 个后处理 Shader、12 个 ComputeShader 恢复保留。
- 初始离线编译通过不代表 Unity 导入、Editor 或 iOS 编译通过。

## 阶段状态

| 阶段 | 状态 | 通过所需证据 |
| --- | --- | --- |
| P0 可恢复基线 | 原始压缩包、旧 IPA 与私有产品提交保留 | 更新设备前备份当前存档 |
| P1 Unity 工程恢复 | Rev16 Windows 构建与 iOS/IL2CPP 导出成功；Unity 固定 2021.3.45f2，Burst 1.6.6 | 无待解决导出错误 |
| P2 资源恢复 | Rev16 本地资源已同步，13 个 iOS Addressables bundle 齐全 | build12 的 iPad Metal 渲染待验证 |
| P3 平台与存档 | Rev6 存档升级、Rev16 营业日保存与冷进程重读通过 | build12 真机原存档和后台恢复 |
| P4 触控与工坊 | 营业日、七项工坊完整功能（r8b）与冷重启持久化（r8c）通过；历史间歇注入计数失败原因未确认 | iPad 硬件触屏待实测；失败记录与复验均保留 |
| P5 IPA | build12 Xcode 26.6 编译、ad-hoc 签名检查、打包及本机 CRC/plist/ARM64/内容核验全部通过 | IPA 已放入交付目录；真机运行另见 P6 |
| P6 iPad 验收 | build6 历史反馈：启动、游玩与存档重启正常 | build12 安装、旧档、模组开关与硬件触屏尚未执行 |

## 外部条件（相互独立）

| 条件 | 状态 | 恢复条件 / 负责人 |
| --- | --- | --- |
| 本地 Unity | 2021.3.45f2 与国际版 iOS Support，导出成功 | 用英文联接路径避免短文件名冲突 |
| 私有 GitHub 仓库 | `XZX317568/probably-stolen-ios`，master 已推送 `504263f` | 不公开仓库或发布 Release |
| Devin Mac | 指定会话 `a33fbd8dddcb4f95babe7da8adc3e244`，Free，Xcode 26.6 / iOS SDK 26.5；编译完成 | IPA 与构建日志已取回并核验 |
| iPad / 安装工具 | 历史用户信息：iPad Air 5 / iPadOS 27 / LiveContainer＋SideStore | 本轮未独立读取设备；沿用已能启动的普通启动方式 |

## 构建路线与边界

本批路线：本机固定 Unity 导出 → 指定 Devin Mac Free 会话编译 → `ios_artifact.py` 打包 → 本机核验 IPA。旧 GitHub Actions 路线属于历史记录。
本机 Unity 使用 `D:/Documents/ps-ios-rev16` 联接到同一 `ios-port` 工程；这是规避中文路径短文件名冲突的构建入口。构建保持 BelowNormal、2 个 worker 与有限 CPU 亲和性。
后续新批次仍按用户明确的构建授权执行。完整 IPA 与还原工程的公开再分发事项另见 [公开分享说明](PUBLIC-SHARING.md)。
只迁移核心包替代的程序集；DLL GUID/fileID 与资源脚本引用一起迁移。
触屏采用 `ProbablyStolen.Port.PortInput` 显式别名，不新增全局 Input 类型。

## 命令与证据

Unity：`D:\Documents\深空当铺\work\Unity2021\Editor\Unity.exe`

```powershell
& 'D:\Documents\深空当铺\work\Unity2021\Editor\Unity.exe' -batchmode -quit -nographics `
  -projectPath 'D:\Documents\ps-ios-rev16' `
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

## 2026-11-04 P2/P3 实际 Player 恢复检查点

### 已确认：离线运行策略

- 新增 `ProbablyStolen.Port.PortPlatform`，只有 `UNITY_IOS` 或单次构建 `PORT_OFFLINE_DESKTOP` 启用离线策略；正常桌面和 Editor 保持既有行为。
- SteamManager 的 Initialized/Awake、ModLoader 扫描与 AssemblyResolve/Harmony、ModSteamGuard、Workshop、Analytics 和桌面文件/外链入口均接入能力判断。旧 DLL Mod 菜单与统计同意项离线隐藏，外链按钮禁用。没有删除被场景引用的组件。
- Analytics 原来已有 `OVERWRITE_DISABLE_ANALYTICS=true`；本次是明确平台隔离，不声称旧版本必定上传。
- **离线工坊内容和逐项开关尚未实现**；旧动态 Mod 入口隐藏不代表完成此目标。
- 实际 r1 Player 暴露旧 `Unity.2D.Animation.Runtime` 的 Burst DirectCall 初始化异常。程序集元数据审计（162程序集）及序列化引用确认没有业务消费者；按次构建排除该DLL及两个HotReload DLL。实际使用的 PixelPerfect 保留。
- `IOSOfflinePlugins` 构建前检查新消费者，出现真实引用即阻断；使用公开 `SetIncludeInBuildDelegate`，finally恢复；iOS还设置 `!UNITY_IOS` Import约束。`extraScriptingDefines` 本身不能排除已导入DLL，不能回退到仅靠define约束的方案。
- r2、r3实际Player没有Burst启动异常，Steam/Analytics未初始化、Mod/Harmony数量0、HotReload程序集为空。这是运行时门禁；iOS IL2CPP、编译期依赖裁剪及AOT保留仍未验证。

### 已确认：真实场景暴露并修复的资源缺口

- r2进入InventoryScene失败：原 `Resources.LoadAll<Sprite>` 图集子资产路径被AssetRipper扁平化，`background`重名、`unknown`物品/窗口图丢失，继发窗口空引用。
- `tools/Build-ResourceSpriteMap.py`只读原`globalgamemanagers`的ResourceManager，按原资源路径、Sprite名称与稳定render-key局部ID精确匹配。**1301 Sprite / 60路径，0不明映射**，核对pivot/border/PPU；图集重排不能按旧rect推测新坐标。
- `RestoredSpriteResources`与`Assets/Resources/iOSPort/ResourceSprites.asset`恢复路径加载语义；RenderHandler/PaperAssets使用生产门面。原`background_fill`路径自身重复条目保持有序，不盲删。
- r3独立Player从中英文菜单，经实际新游戏按钮listeners，进入InventoryScene，0运行时错误；已查看`new-game.png`，场景、中文操作提示和初始物品显示正常。不是物理点击/触屏证明。
- r3发现15个掉落表全空。原导出`.asset`确实只有脚本头；只读原Windows序列化数据与DLL元数据，恢复**15资产 / 97条**，包含所有概率、enabled/locked、种子、曲线、历史设置及TableGroup原引用，不随机填表。
- `tools/Recover-LootTables.py` 使用 UnityPy1.23.0 + TypeTreeGeneratorAPI0.0.10。生成器用于业务泛型字段，Unity标准base typetree用于正确对齐MonoBehaviour头，严格校验对象字节全部消耗。只写当前工程缺失字段，存在不同业务数据即拒绝覆盖。
- `IOSLootValidation.Validate`核对Unity实际导入后的全部字段、曲线和真实对象引用，已在r4构建门禁通过。Unity内部curve infinity=2对应公开API ClampForever=8，不可按枚举数字硬比。
- SpriteDict的6个空条目和2个`retired_farmer`重复警告已追到原`level1`本身的数据；原始明细记录在`loot-recovery.json`。不凭警告删除场景条目或臆造替代头像。
- 中英文切换时`DiscordNote`短暂用西文字体排版旧中文字符串；TMPLocalizer改为本地化字符串返回时同步更新字体，ChangeFontOnly仍响应Locale事件。r4真实运行正在验证。

### 命令、证据和当前现场

- 新恢复工具及测试只针对移植工程，原游戏/原导出不写。
- UnityPy依赖位于`D:/Documents/深空当铺/work/tools/unitypy`，Python为`C:/Users/28198/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`；执行工具前设置`PYTHONPATH`，不要调用WindowsApps的python别名。
- 证据：`docs/evidence/resource-sprite-map.json`、`loot-recovery.json`、`offline-player-assembly-audit-r1.json`、`offline-player-r1`、`offline-player-r2`、`offline-player-r3/PortSmoke`。
- `2d-migration-config.json`与`2d-script-migration.json`只是0引用/0修改的dry-run，**没有迁移一整套2D包**。
- r4构建`work/unity-windows-smoke-offline-r4.log`实际退出0；报告为808080554字节、25.59秒。完整Unity日志含本机许可标识，不提交。
- 当前包：`build/windows-smoke/ProbablyStolenSmoke.exe`。旧r1/r2/r3分别在`build/windows-smoke-offline-r1/r2/r3`，不作为验收候选。
- 实际Player运行输出：`C:/Users/28198/AppData/LocalLow/ProbablyStolenPortTests/ProbablyStolen-WindowsSmoke/PortSmoke`。调用生产UI listeners而非另造场景；PNG由Player ScreenCapture生成。
- Windows电脑UI工具两次因native pipe不存在而不可用；不能把自动UI回调运行当人工点击、触屏或完整游玩验收。
- r4新增`-port-smoke-save`：独立域内创建明确非默认存档fixture，通过真实SaveGame保存两次形成历史；后续以新进程`-port-smoke-load`和`-port-smoke-load-history`调用当前LoadGameUI实际按钮，比较11个库存完整节点、资金/日期/剧情/设置。**截至本段写入，重启比较尚未执行。**

下一条：收取r4新游戏/保存的runtime.json与原始Player日志，再串行启动latest/history加载。失败先定位真实差异，不删除对比字段让测试变绿。P4触控、离线工坊、P5云端/IPA、P6设备仍未执行。

## 2026-11-04 P3 Windows 新存档与历史存档冷重启通过

### 已确认

- `tools/Test-OfflinePlayer.ps1`已实际运行：r5新游戏→真实SaveGame两次；r6两个新进程分别经当前LoadGameUI的`LoadLatest`与历史`Load`按钮listener读取同一slot2。
- **最新存档与历史存档均为0差异、0运行时错误**。比较11个实际库存全部SaveItemNode（含数量、布局、旋转、翻转、子物品关系和TagState）、完整StoreClientData、资金、日期、租金/贷款计时、难度/场景/运行ID、中文店名和设置。
- fixture在原规则允许的位置放置3件独立垃圾物品，均旋转90度且翻转；最新资金596、历史资金567，日期均第1天。两个读取结果确实不同，证明没有把历史按钮误接最新存档。
- 已查看r6 `loaded-latest.png`：596资金、3件旋转/翻转物品和中文日期正确，原场景无粉色材质或缺字。此前r4菜单中英切换的DiscordNote缺字警告已消除。
- 真实生产LootRegistry初始化了15表/组，全部非空并可抽取；逐表计数和样本在`loot-runtime.json`。不是用新辅助表替代生产注册。
- 当前候选仍为`build/windows-smoke/ProbablyStolenSmoke.exe`（r6，808080042字节，构建26.33秒）。构建退出0，原company/product已恢复。r5→r6仅改测试比较器，不改生产存档代码或数据，因此复用r5有效的新建/保存证据，未重复生成新槽。
- 测试限定独立存档域，没有打开或导入原Windows存档。自动测试正常退出进程后重启，不是同进程内存重新读取；强杀/锁屏/后台恢复留给后续对应验收。

### 真实失败与修正（不算生产存档缺陷）

- r4测试fixture错误地要求原版不可堆叠的`junk`一次接收3单位，真实slot检查拒绝，因此测试主动失败。改为3个独立物品走正常TryInventorySlot/TryAcceptOnce，没有放宽业务规则。
- r5首次加载对比只报musicVolume/dialogSpeed；实际保存前后JSON均为0.37/0.73，ES3文件也正确。JValue构造值为Single，读取expected JSON为Double，DeepEquals误判。r6让实际值通过同一JSON round-trip边界后精确比较，不加宽容差、不排除字段。
- 原SpriteDict6空项/2重复仍作为已追源的原版数据警告保留。`BargainUIManager.CreateWindow`在inactive Footer下测量“声望倍率”的警告仍未修；会影响信息图标位置，下一步随实际议价窗口验证处理，不能吞warning当P2全过。

### 证据与可重复入口

- `docs/evidence/offline-save-r5/new-save/`：有效新建、保存fixture；r5/load-latest保留比较器误报证据。
- `docs/evidence/offline-save-r6/result.json`：两个独立进程PID/退出码/结果；子目录各有Player日志、runtime.json、实际截图和`*-comparison.json`（differences为空）。
- `docs/evidence/windows-offline-build-r6.json`、`unity-project-validation-offline-r6.json`、`loot-validation.json`。
- 完整重放：`& ./tools/Test-OfflinePlayer.ps1 -EvidenceDirectory '<新的绝对路径>'`。若仅读取已有有效fixture：加`-ResumeLoad`。不得覆盖现有证据目录。
- Addressables每次构建生成的link.xml/meta已加入精确忽略规则，不把它当人工维护的AOT保留配置。真正针对存档反射类型的AOT/link配置**尚未实施**。
- 重新查询Docker Hub固定镜像标签仍在25秒超时；没有下载镜像或触发CI。该外部条件继续保持“未核实”。本机仅有Windows Build Support，iOS平台编译需后续固定GameCI导出环境。

### 下一步（同一负责人继续，不必重新登录或重跑已通过检查）

1. 补齐P2核心营业日实际界面/交易/物品操作，定位并修复BargainUIManager首次inactive测量，保留当前美术布局。
2. P3针对真实ES3反射路径建立AOT/link保留。入口：`Assets/Plugins/Assembly-CSharp-firstpass/ES3Internal/ES3TypeMgr.cs`、`ES3Reflection.cs`、`ES3Types/ES3ReflectedType.cs`，以及PlayerStore/StoreStation/SavePreviewData/SaveHistoryEntry/SaveItemNode的实际字段图。不要保留整个程序集来掩盖缺少分析，也不要把Mono通过当IL2CPP通过。
3. P4先做显式PortInput统一快照及生产输入消费者/UGUI接入，保持普通鼠标模式；不使用全局Input遮蔽。再按原KeyBindHelper动作做安全区工具条和触控回归。
4. 离线工坊选品/授权条件/静态适配/汉化/开关、P5双job/真实IPA、P6目标iPad均未完成，仍属于最终目标。

## 2026-11-04 P2/P3 营业日、议价窗口与存档 AOT 检查点

### 已确认：真实营业日与自动保存冷启动

- 新增`OfflineBusinessDaySmoke`，由原`OfflinePlayerSmoke`的真实新游戏流程接入。测试驱动卷帘门/铃/对话/交易/睡袋/营业结算的生产回调；物品移动走实际GraphUtils/slot规则，没有伪造交易或保存器。
- `docs/evidence/business-day-r1/result.json`：两个新进程均exit0。第一天买入5件物品共95资金，随后两次卖出29及32资金，余额550→455→484→516；夜间电力费5，第二天余额511。
- 结算界面自己执行SaveGame，测试只在之后捕获期望值，没有再手动保存掩盖自动保存失败。新进程从当前LoadGameUI加载slot3，11库存完整节点、资金/日期/剧情/设置**0差异**。
- 正常客户队列已耗尽且CanEndDay允许关店。事件记录`visited=4`是外层交易循环次数，不是总接待人数；最后剧情客户可在铃的自动下一位/对话推进期间完成，不把该字段宣传为精确客流统计。
- 已实际查看导师到店、购买平板及营业结算截图：中文、物品、金额、按钮显示正确，无粉材质或缺字。测试仍是实际Player中的回调驱动，**物理鼠标和触屏未验收**。
- 早期business构建r1仅测试代码把long物价赋给int导致编译失败，已修正为long，未改业务物价类型。成功营业日使用r2构建，现归档`build/windows-smoke-business-r1`。当前候选已更新到r4，见下文。

### 已确认：议价窗口两处真实布局缺陷修复

- `BargainUIManager`不再在隐藏Footer下测量“声望倍率”；等实际显示后再测量并定位信息图标。首场景和实际展开均无原警告。
- 第一轮实际展开发现宽屏面板x最大2186，超过1920；4:3面板x最大1639，超过1440。`docs/evidence/bargain-layout-r1/`保留失败报告与画面。
- 修复`BargainPanelDock`：在原ZoomFollower之后执行，只在打开、分辨率或原缩放档位变化时，将交易/议价整组窗口移回当前UI相机视口与safe area交集。没有增加另一套缩放，也不每帧阻止用户拖窗；LetterboxManager及原停靠体系保持负责视口。
- `docs/evidence/bargain-layout-r2/`真实Player退出0，6个状态全部fitsScreen=true：1920×1080→1440×1080，1→0.5→0.75→1倍，再回1920×1080。两块窗口一起核对范围，图标x201.5与可见中文标题宽度72.01匹配；生产按钮切换关闭成功。已查看4:3实际截图，两面板完整可见。
- 布局测试先验证day2存档，再采用**不保存的解锁/卖家fixture**，不是自然推进到议价解锁剧情。背景保留原晨报/教程层，不把该场景当触屏可用性成品。六个状态不是六台iPad或Metal证明。

### 已确认：针对实际存档图的 AOT 配置已生成并接入门禁

- `IOSSaveAot`从ES3真实GetSerializableFields/Properties展开PlayerStore、StoreStation、SavePreviewData、SaveHistoryEntry及索引集合；补充JsonUtility的SaveState/SaveItemNode及字形无关的数据字段。
- 生成并固定`Assets/iOSPort/link.xml`和`SaveAotHints.cs`：**53数据类型（51游戏类型+System.Action/ValueTuple）、659字段、3属性、32闭合集合、14序列化器**。保留构造器和序列化回调，泛型集合提示方法不在运行时调用。没有全程序集preserve。
- System.ValueTuple<string,int>是探险日志的真实反射类型，保留Item1/Item2；StoreEvent.AddClientFromEvent是未赋值的旧空Action字段，实际业务使用addClientFromEventActionId，保留原空字段语义，不删除或自造委托保存格式。
- ValidateProject已调用IOSSaveAot.Validate，生成物与真实成员图不一致即失败。Windows/Linux换行规范化，避免跨平台假失败。正常构建仅校验，不偷偷改生成物。
- `docs/evidence/save-aot-inventory.json`及r4项目门禁已通过；**IL2CPP裁剪/实例化尚未执行**。本机仍仅Windows Build Support，不把Mono冷启动结果算iOS验证。

### 当前候选、命令、证据

- `build/windows-smoke/ProbablyStolenSmoke.exe`：business-r4，808095946字节，构建25.86秒，exit0。独立company/product不变，工程设置已恢复。
- 构建/门禁：`docs/evidence/windows-business-build-r4.json`、`unity-project-validation-business-r4.json`；完整日志`work/unity-windows-business-r4.log`不提交。
- 完整营业日：`& ./tools/Test-OfflinePlayer.ps1 -BusinessDay -EvidenceDirectory '<新的绝对目录>'`。
- 已有day2 fixture复用：`& ./tools/Test-OfflinePlayer.ps1 -BusinessDay -ResumeLoad -BargainLayout -EvidenceDirectory '<新的绝对目录>'`。
- 重新生成AOT：固定Unity带`-batchmode -quit -nographics -projectPath <ios-port> -executeMethod IOSSaveAot.Generate -logFile <新日志>`。仅数据结构变更时生成并审查差异。
- `OfflinePlayerSmoke`现在在最外层展开嵌套IEnumerator，子流程异常能被记录并返回非零，不再有子协程异常后悬挂的测试漏洞。
- 当前没有待完成构建或测试Player。旧成功包与失败证据均保留，原游戏及原存档未写。

### 下一条实质工作

开始P4：先读`Assets/iOSPort/Scripts/TouchInputBridge.cs`、`InputActionManager.cs`、`KeyBindHelper.cs`、`InputActionHandler.cs`及当前UGUI输入模块。重构为命名空间内显式PortInput＋每帧唯一快照；内部采集始终读取UnityEngine.Input；禁止全局Input遮蔽。普通Windows鼠标保持原行为，预览显式开关。
优先打通真实消费者与UI模块、按下/保持/释放时序、长按互斥/拖拽/取消，再做安全区原风格工具条和生产路径测试。当前触控仍是旧方案，**P4未通过**。
后续仍包含离线热门工坊选品/分发条件/静态集成/中文/逐项开关，P5双job与真实IPA，P6设备验收。私有仓库推送/额度/固定镜像与目标iPad信息只阻塞对应后期环节，未因本轮本地测试完成而消失。

## 2026-11-04 P4 统一触控链与真实 Player 检查点（touch-r6）

### 已确认

- 41个游戏输入消费者显式接入命名空间内PortInput；第三方保持原输入。TouchInputBridge采集原始UnityEngine.Input，每帧同一快照供InputActionManager及UGUI使用，关闭触摸转鼠标重复路径。无全局Input类。iOS默认启用，Windows仅`-port-touch-preview`启用，Editor不强制接管。
- PortGestureMachine：轻点Down/Up分帧，8逻辑点拖动（起点Down先于移动），0.4秒长按仅右键，快速划动保留末端，连续轻点不丢失。双指/取消/后台释放，不提交物品落点。ItemMouseDragHandler.CancelTouchDrag恢复ghost而不调用EndDrag；PaperEditor取消还原编辑，ScratchInput清除笔划。
- 原UGUI风格工具条通过fingerId独占，第二根工具条手指不会进入游戏双指手势；KeyBindHelper负责动作绑定。快捷转移修饰键持续到目标轻点Up完成后释放；数量使用生产AdjustTouchAmount，不伪造Ctrl/Shift。
- 工具条经PortTouchCanvas标识，纳入LetterboxManager既有全屏dockCamera，不另造相机/缩放体系。1440×1080实际截图已检查：黑边不再遮住工具条，中文按钮完整，核心交易区域不被挡。
- `input-state-machine-r3.json`七组状态机测试通过；其后状态机未改，复用有效证据。`input-consumers-r3.json`41个显式消费者。Unity真实构建/运行时及Editor编译均通过。
- `touch-input-r6/result.json`：PID10108，exit0，0运行时错误。原始触点经过实际桥、生产handlers、UGUI：新游戏菜单/配置页各一次点击；拖物；第二指点击顺/逆旋转、翻转、复位；双指取消且完整库存编码不变；长按无左击；正常落物改变位置而不增减实例/数量；操作→展示柜→点物品成功转移并释放修饰键；独占按钮和取消清理通过。
- `touch-desktop-regression-r6/`：PID24736冷进程通过原LoadGameUI加载day2存档，11库存、资金/日期/剧情/设置0差异。runtime明确`touchMode=false`、`touchBridgeRunning=false`，无触控模式劫持；此项是普通模式启动/加载回归，不冒充物理鼠标操作验收。

### 已修正的真实失败与测试限制

- touch-r1：sceneLoaded取消调用尚未初始化的OverlayHandler.HideTooltip；改为只有真实拖拽物品时调用CancelTouchDrag，遵守其余handler自己的初始化门禁。
- touch-r2：测试错误理解GraphUtils.TryAcceptOnce返回值。它返回未转移余数（成功0），SlotMarker.TryAcceptOnce才返回接收量。修测试并核对parent，未改业务规则。
- touch-r4：自动输入通过，但实际4:3画面工具条被Letterbox黑边遮盖；修复至既有dockCamera后r5/r6通过。保留失败画面，不能只看自动测试绿灯。
- desktop-r5：新建触控档改变了最近存档排序，旧测试拒绝加载原营业日档。r6测试滚动真实虚拟列表，以BoundPlate只读反射核对slot，再点击该行的生产加载按钮。没有改存档日期/内容、删除新档或绕过LoadGameUI。历史入口也按同槽位展开；修改后的历史入口尚未重跑。
- r6只新增测试/报告字段，生产输入实现与r5一致。触点由测试注入；欢迎层关闭/语言切换的fixture仍使用原回调。未证明iPad硬件触摸、软键盘、Metal或IL2CPP。

### 当前候选及复现

- `build/windows-smoke/ProbablyStolenSmoke.exe`：touch-r6，808130884字节，25.725秒，Unity退出0；独立存档域ProbablyStolenPortTests/ProbablyStolen-WindowsSmoke。工程company/product已恢复。
- 构建证据：`docs/evidence/windows-touch-build-r6.json`、`unity-project-validation-touch-r6.json`。完整Unity日志`../work/unity-touch-build-r6.log`含本机许可证标识，不提交。r1～r5旧包已保留在build/windows-smoke-touch-r*。
- 构建命令：固定Unity `-batchmode -quit -nographics -buildTarget Win64 -projectPath <工程绝对路径> -executeMethod IOSBuildSetup.BuildWindowsSmoke -logFile <新日志>`。构建前必须将旧build/windows-smoke移动到验证过的工程内新归档目录，不覆盖旧包。
- 触点：`& ./tools/Test-OfflinePlayer.ps1 -TouchInput -EvidenceDirectory '<新的绝对路径>'`。
- 普通模式既有营业日档：`& ./tools/Test-OfflinePlayer.ps1 -BusinessDay -ResumeLoad -EvidenceDirectory '<新的绝对路径>'`。

### 下一条实质工作：P4仍未通过

1. 验证数量±与×10/×100、实际分堆落物及保存重启；按原物品容量规则选fixture，不把junk强行改成可堆叠。
2. 双指列表/库存滚动、面板移动/缩放目前已接原API，但尚未生产回归；补真实命中、互斥和不同dpi/宽高比。
3. 继续/返回/设置/排序/丢弃/固定/下一客等情境入口与完整触点营业日尚未完成。文本输入与iPad软键盘待验收。requiresHold源码目前仅发现定义，无业务SetRequiresHold调用；后续若实际内容使用再核实，不能宣称已验收。
4. 后续离线工坊、P5双job workflow/真实IPA、P6真机仍未完成。旧workflow不要触发。私有仓库推送授权/Actions额度、固定镜像可取得性、目标iPad型号/系统/安装工具仍只阻塞对应云端和安装环节。Unity登录/许可证已确认有效，不要求用户重新登录。

## 2026-11-04 P4 按住确认与真实设置列表（touch-r8）

### 已确认与修复

- 上一检查点提交`98cd146`。继续审查发现真正的按住确认入口是`IHoldClickable`：StoreBell、StoreDismissButton、StoreSecButton、Shotgun；不是没有调用点的SelectableElement.SetRequiresHold。通用长按右键会让这些入口无法按住确认，原工具条下一客短脉冲也无法满足StoreBell的0.4秒门禁。
- TouchInputBridge只在手势起点通过EventSystem真实第一命中、Interactable可用状态和IHoldClickable.ShouldRequireHold解析语义。明确需要确认的控件使用左键保持；其他区域继续0.4秒长按右键。PortGestureMachine仍是唯一边沿状态机，快速连续点击进入按住控件也保留分帧Up/Down。
- 修复取消时的真实副作用风险：旧PortStandaloneInputModule.CancelPointers会发送pointerUp，若按住已超过阈值，Interactable可能在失焦时执行确认。现在先取消原hold再释放UI指针，Interactable也拒绝Cancelled帧提交。
- 下一位顾客工具条改为原KeyBindHelper绑定的真实按住/释放，不自动伪造满足时间的长按。移出按钮或取消先清StoreBell的原计时，再释放键；普通短按呼叫新客仍保留原规则。StoreBell对取消快照停止计时，不把后台释放当确认。
- `input-state-machine-r7.json`8组通过，增加明确左键按住、取消、连续触点进入及释放顺序。
- `touch-input-r7/`与`touch-input-r8/`真实Player均exit0、0错误。新增生产门铃回归：短按不响；按住0.5秒后ResetState取消不响；正常按住释放响铃；工具条相同取消/确认路径且键释放。验证实际Interactable/StoreBell计时字段与实际AudioSource播放，不直接调用OnClick/RingBell。**这是未保存的“已有顾客＋店铺关闭”条件fixture，使用真实响铃效果验证生产回调，关闭店铺避免改变客户队列；不是实际接待/遣返客户完成证明。**
- `touch-input-r8/touch-input/touch-scroll.json`：从工具条打开生产设置窗口，原始双指触点命中其真实ScrollRect，位置1.0→0.96674186，期间无左/右点击；返回先收起操作面板、再关闭设置通过。已查看实际`touch-options-scroll.png`：中文及图标可见，窗口完整，工具条未遮住内容。库存双指、面板移动/捏合尚未验收。
- Test-OfflinePlayer增加模式门禁：预览要求touchMode/touchBridgeRunning为true；普通模式要求两者为false。不能只在报告里记值而不检查。

### 候选与证据

- 当前`build/windows-smoke/ProbablyStolenSmoke.exe`：touch-r8，808139076字节，构建25.452秒，exit0。`windows-touch-build-r8.json`、`unity-project-validation-touch-r8.json`及touch-input-r8是有效证据；r7只相差新增设置列表测试，生产实现相同。完整Unity日志仍仅在`../work/unity-touch-build-r7.log`、r8.log，不提交。
- touch-r6/r7旧包分别保留在build/windows-smoke-touch-r6/r7。本轮没有修改正式存档域、游戏物品容量、Unity版本或远端。
- 初查分堆数据：maxSlotAmountItemFunc设置集中于UnusedDirectory；其脚本GUID未在现有场景/prefab中找到引用。不能用不堆叠的junk编造100份库存，也不能擅自启用未用物品目录改变内容。下一步先从实际运行DirectoryMaster注册表确认可堆叠物品/库存规则；若本版无实际可堆叠物品，区分原能力覆盖与后续离线内容需求。

下一步仍为P4生产触点营业日、真实库存/面板双指、文本输入及更高dpi/宽iPad布局，之后离线工坊和P5/P6。下一条可执行调查是`OfflineBusinessDaySmoke.cs`的真实营业日流程：将现有回调驱动改成可选触点驱动，先接门铃/卷帘门、对话与交易，不改原回调模式已通过的合同。所有新失败保留证据，不能把r8基础输入通过标为P4完成。

补充已确认：`touch-desktop-regression-r8/result.json`普通模式冷进程PID15884退出0；原day2档11库存及资金/日期/剧情/设置0差异，touchMode=false、touchBridgeRunning=false。当前没有运行中的构建或测试Player。

## 2026-11-04 P4 原始触点完整营业日与自动保存冷重启（touch-day-r1）

### 已确认

- 扩展原OfflineBusinessDaySmoke为可选触点模式，保留原回调入口。触点模式的卷帘门/门铃/睡袋/交易平板走实际EventSystem射线；对话继续走工具条KeyBindHelper；移动物品只查询可用slot以决定目标，再通过TouchInputBridge→ItemMouseDragHandler真实拖放，不调用TryAccept/UncheckedAccept等写库存方法，也不主动RefreshCounterItem掩盖输入链缺口。
- `docs/evidence/touch-day-r1/result.json`：第一进程PID25672与冷重启PID9732均exit0、0运行时错误。实际正常教程日完成：导师、卖家、两次买家，完整队列结束后关店/睡袋/营业结算。买入5物品95资金，卖出29和32；550→455→484→516，夜间电费5，第二天资金511。
- 结束营业由真实UGUI按钮接收触点后自动保存；测试仅捕获期望值，没有补调用SaveGame。冷进程通过触点打开加载界面及点击slot12的真实加载按钮，11库存完整节点、日期、资金、剧情、设置0差异。
- 已检查实际购买平板、营业结束、加载后夜间报告截图：中文文字与金额可见，4:3交易/结算按钮完整可点。重启时加载了原显示设置（截图1920×1080），不能将其说成重启也固定4:3。
- 测试初始化关闭欢迎层、切换语言和关闭初始操作提示仍调用原回调；核心营业日的用户操作均是原始触点注入，不是硬件iPad输入。第一天没有出现可选对话分支，因此只证明此日的对话推进，不扩大为全部选择分支验收。
- `windows-touch-day-build-r1.json`：808147268字节，27.176秒；原成功包保留在build/windows-smoke-touch-day-r1。本轮后续仅修改测试，生产输入实现仍为b37d233。

### 可执行入口

- 完整新游戏/营业日/冷重启：`& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -EvidenceDirectory '<新绝对目录>'`。
- 复用有效营业日档：加`-ResumeLoad`。它使用独立touch-day-expected.json，不覆盖原business-day-expected.json。加载按槽位识别生产UI行，不依赖最近存档排序。
- 平板手势测试：`& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -TouchPanels -EvidenceDirectory '<新绝对目录>'`。先核对原存档，再在不保存的卖家fixture中验证1440×1080和1728×1080的原平板缩放档位与双指平移。

### 面板测试失败与最终结果

- touch-panels-r1：测试以为StoreUIManager.CloseAllUI会关闭夜间报告；该方法实际只关Notebook/News/Negotiation，报告仍挡住世界平板。修为真实工具条Back关闭报告，不改游戏窗口规则。
- touch-panels-r2：正文中心没有满足窗口目标的合并断言，原失败日志未细分遮挡与ScrollRect原因，不能认定为列表拦截。测试改在确实命中StoreUI且不属于ScrollRect的标题栏执行窗口手势，保留正文控件自己的语义。失败证据保留。
- touch-panels-r3：fresh Player PID23628退出0、0运行时错误。1440×1080和1728×1080均通过真实世界平板打开、标题栏双指缩放（localScale 0.499375761→0.3745318，原缩放档位1→3→1）、平移（约-60,-20像素）和原关闭按钮。已检查两比例最终截图，平板、资金、中文和工具条可见。证据docs/evidence/touch-panels-r3/touch-panels/touch-panels.json及同目录PNG；windows-touch-day-build-r4.json为对应构建，构建退出0。测试卖家fixture没有加入售卖物品，空列表与禁用购买按钮是预期，不代表再次交易验收。

## 2026-11-04 P4 文本输入的取消/完成（touch-text-r1）

- 营业日/平板测试检查点：`9c2b0bb`。Unity Hub登录与许可证仍有效。
- 发现并修复工具条返回的实际缺口：TMP从键盘Event处理Escape，不读取PortInput；原返回只发虚拟Escape，不能可靠设置wasCanceled，可能让重命名提交或保持焦点。现在输入时先走TMP公开ProcessEvent、提交/结束编辑流程，不发送游戏热键；取消恢复原文并保持wasCanceled，完成恰好一次onSubmit/onEndEdit。结束回调若选择新输入框，不再把新焦点清空。
- 输入期间工具条显示“取消输入/完成输入”（英文Cancel edit/Done）；清除已挂起的快捷转移修饰键，其他动作沿用热键抑制规则。
- `touch-text-r1/result.json`：PID22324 exit0、0运行时错误。触点打开真实LoadGameUI标题重命名，键盘字符事件输入“触屏测试 Shop 123”，分别取消、提交、恢复原名“学徒”。onEndEdit均1次，取消onSubmit=0且wasCanceled=true，提交/恢复onSubmit=1且wasCanceled=false；期间工具条设置热键被抑制。随后通过触点加载同一营业日档，11库存及关键进度仍0差异。
- 已检查touch-text-commit.png：中英文与数字、光标、取消/完成按钮显示正常。字符使用TMP事件注入；没有验证iPad原生键盘、中文IME组合或键盘遮挡。
- 构建：`windows-touch-text-build-r1.json`，808156996字节、25.863秒、Unity退出0；原成功包保存在build/windows-smoke-touch-text-r1。完整Unity日志仅位于`../work/unity-touch-text-build-r1.log`，不提交。
- `touch-grid-r1/result.json`：PID17828 exit0、0运行时错误，先通过触点加载并核对已有营业日档。使用OverlayHandler原选择物品窗口与100个未保存junk物品fixture（生产ShowChooseItem装入，未改容量/规则），双指上移使GetScroll 0→0.4，反向恢复0，原库存编码不变、误选择0次、没有物品拖动；工具条返回触发一次真实取消。已检查1440×1080截图，网格、滚动条、标题、按钮完整。不是正常背包被改成可滚动，也不是另建的测试控件。
- `touch-grid-r1/touch-grid/registered-item-directories.json`：运行时27个GameItem目录、513个唯一ID，没有注册UnusedDirectory。源码maxSlotAmountItemFunc赋值只在未注册的UnusedDirectory；原GameItem.MaxNumAdd在物品和库存均无容量回调时默认1。当前注册原版内容没有可直接用来证明分堆的fixture；不启用UnusedDirectory、不伪造junk堆叠。后续离线内容若提供实际堆叠能力，应再验证数量及倍率的正向路径。
- 库存滚动构建：`windows-touch-grid-build-r1.json`，808160580字节、24.831秒；原成功包已保存在build/windows-smoke-touch-grid-r1。完整Unity日志`../work/unity-touch-grid-build-r1.log`不提交。
- 数量/×10/×100按钮现在仅在原ItemMouseDragHandler.maxRemove>1时显示，普通单件物品不出现无效按钮；原数量调整能力保留。`touch-tools-r1/result.json`：PID27052 exit0、0运行时错误，新的单件物品数量按钮隐藏断言通过，原物品拖动/旋转/翻转/复位/取消/正常落物、快捷转移、门铃按住确认与取消、真实设置滚动仍通过。已看touch-held-toolbar.png，4:3工具条只显示实际可用动作，没有遮住核心物品区。
- 当前可执行包：build/windows-smoke/ProbablyStolenSmoke.exe（touch-tools-r1），808161092字节、26.101秒，Unity退出0。证据windows-touch-tools-build-r1.json、unity-project-validation-touch-tools-r1.json和touch-tools-r1目录。文本与网格报告对应前两个归档包；最新包只追加数量按钮可见性分支和测试断言，没有修改已验证的文本/滚动路径。完整Unity日志`../work/unity-touch-tools-build-r1.log`不提交。

### 交接后的下一步

- 本轮构建/Player进程已结束，没有待收取会话。原游戏与存档域不变。
- P4余项：真实对话选择分支、剩余操作面板功能、触控提示文案、高dpi与更宽比例，iPad原生软键盘/IME与硬件触屏。下一条本地调查：读取`Assets/Scripts/Assembly-CSharp/StoreUIManager.cs`中ToggleControlHintOverlay及其场景controlHintOverlay引用，沿原提示/本地化入口做仅触控模式文案适配，不修改原语言表key/条目。
- 核心营业日已有有效touch-day-r1，无生产路径变化不需要重复跑完整一日。文字/网格独立复现分别为`& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -TouchText -EvidenceDirectory '<新绝对目录>'`和同命令替换为`-TouchGrid`；旧结果不覆盖。
- 热门/好评工坊离线内容、汉化与逐项开关尚未完成；P5双job workflow/IPA、IL2CPP/Metal与P6真机尚未执行。云端仍缺私有仓库/推送授权、额度与固定iOS镜像取得证据，真机仍缺设备/系统/安装工具。不触发旧workflow、不再次要求Unity Hub登录。

## 2026-11-04 P4 触屏提示与语言切换回归（hints-r3）

- 新增PortTouchHints：复用原操作提示背景/字体/布局，触控模式显示6行触屏指南；8个原教程提示通过TMPLocalizer/LocHelper显示轻点、长按、拖动和工具条操作。原表、key、条目ID与剧情状态不变，普通桌面继续显示原快捷键提示。工具条返回可关闭原提示层。
- r1未通过：Localization完成回调内同步GetTable造成WaitForCompletion重入；改用已核对SharedTableData GUID与条目ID，不在回调加载表。中文指南曾溢出，精简为6行并保持28字号。r2触控通过，但桌面语言切换触发rentTMP缺字；StoreCalendar在Update刷新文字，而协程切语言后ChangeFontOnly先切换字体，旧中文会以英文字体渲染一帧。改为LateUpdate刷新日历，增加同帧实际日历文字/字体断言。
- r3已确认：Unity构建exit0（808170988字节、26.316秒）；普通Player PID21384与触屏Player PID27012均exit0/errorCount0，无缺字告警。两种模式各核验8条真实教程的中英文显示；原LocalizedString取值仍为原文。中英文×1440/1728共8张真实提示截图已检查，修正指南标题压背景上边线，文字无溢出、关闭入口可用。报告：desktop-hints-r3、touch-hints-r3；构建和校验：windows-touch-hints-build-r3.json、unity-project-validation-touch-hints-r3.json。
- 该测试先加载并核对现有营业日档，之后只测未保存的显示/路由；不能据此宣布双击、多选框选、iPad硬件触屏已通过。r1/r2失败证据保留，完整Unity日志仅保存在../work/unity-touch-hints-build-r1/r2/r3.log，不提交。
- 复现命令：`& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -ControlHints -EvidenceDirectory '<新绝对路径>'`；普通模式改用`-BusinessDay`。
- 工坊实际AppID为4348910（ModWorkshop/SteamManager）。官方热门浏览URL：`https://steamcommunity.com/workshop/browse/?appid=4348910&browsesort=trend&section=readytouseitems&days=90&actualsort=trend&p=1`。现有Playwright访问22.7秒后ERR_CONNECTION_TIMED_OUT；agent-browser CLI不在PATH。未取得排名证据、未选定/下载模组，不创建空开关冒充完成。此网络问题只阻塞选品。
- 下一步：P4真实对话分支（含禁用项）、剩余动作与高dpi；云端仍待私有仓库推送授权/额度，目标iPad信息仍待提供。本机登录无需再次处理。

## 2026-11-04 用户授权私有推送和云端编译 / P5接线

- 用户明确回复“授权你推送编译”，随后要求代操作。已创建私有仓库`https://github.com/XZX317568/probably-stolen-ios`，origin绑定该仓库，权限admin/push已确认；尚未把“已创建”算成“已推送”。本地分支master，首次推送保持该分支。
- 账户GitHub Free；2026年11月billing usage API目前只列Actions storage（净费用0），没有Linux/Windows/macOS构建分钟条目。正式workflow限制Ubuntu90分钟、macOS60分钟；artifact短期保留1天（诊断3天），不购买额度，不开启缓存扩充存储。
- 本地Docker manifest检查仍因registry-1.docker.io超时失败，不能据此判定标签不存在。新增独立preflight模式，可在GitHub Ubuntu检查固定镜像而不激活Unity/启动macOS。模式默认preflight，正式build必须明确选择并确认额度。
- 已用GitHub API核对固定action提交：GameCI v4 4423ee75828dff56037d1d1cfdac6b68e3a6ba00、checkout 11d5960a326750d5838078e36cf38b85af677262、upload ea165f8d65b6e75b540449e92b4886f43607fa02、download d3f86a106a0bac45b974a628896c90dbdf5c8093。官方macos-15镜像清单仍含Xcode16.2。
- GameCI真实许可链：build-parameters.ts从UNITY_LICENSE的DeveloperData解出序列号并遮蔽；Ubuntu activate.sh仍需邮箱/密码+序列号激活。不能只读activate.sh就误判UNITY_LICENSE无效，也不能把本机Hub会话当容器许可。新仓库Secrets列表为空，尚无云端激活证据；没有读取本机密码/许可内容。用户须经安全交互提供凭据，不在聊天提交。
- 替换旧macOS-only workflow：Ubuntu启动即iOS→BuildIOS项目校验/输入状态机/Addressables/导出→验证Data/Raw/aa与tar→macOS16.2设备ARM64 Release→固定build settings定位app→校验iPad/横屏/iOS12/Bundle ID/资源→逐Mach-O和framework/app ad-hoc签名并验证→Payload IPA。没有使用ldid、没有Apple开发者签名，设备安装仍待验收。
- `tools/ci/test_ios_artifact.py`5项通过（真实打包检查函数的配置/路径/旧bundle/IPA结构/日志过滤），actionlint1.7.12通过。Python测试不替代Mac签名或iOS编译。完整Unity日志不直接上传，CI导出诊断逐行过滤许可/身份/凭据类信息。
- P4新对话测试touch-choices-r1实际未通过：Unity构建成功、Player PID16996 exit1，提示“Choice label missing or clipped”；原鉴定师晋级分支还记录了`$`物品标识缺失。尚未确认裁剪根因。已将截图移到断言前并增加索引/文字/尺寸诊断，后续修复不放宽断言。测试走原CreatePromotionOffer的三项分支，计划核验资金不足禁用与“以后再说”真实回调；不保存fixture，不能宣称该项通过。

### 远端交付与许可交互状态

- `db3a9e6`已成功推送origin/master（仓库保持PRIVATE，默认分支master）。首次请求workflow_dispatch收到404，Actions workflows列表暂时为空；远端contents API已确认`.github/workflows/ios.yml`存在，Actions enabled=true、allowed_actions=all，仓库未归档/未禁用。尚未取得预检run，不能报告云端运行成功；后续检查GitHub对首次大体积推送的工作流登记状态。
- GameCI官方`docs/03-github/02-activation.mdx`要求Hub许可证页Add→Get a free personal license生成ULF，即使已登录/已有许可也可能尚未生成。仅检查文件存在性：`C:/ProgramData/Unity/Unity_lic.ulf`与用户Roaming路径均不存在；没有读取凭据内容。用户已要求代操作，但Computer Use native pipe连续恢复尝试仍不可用，不能代点Hub。已请用户只完成Hub免费个人许可添加；没有该选项时发页面截图。不要求用户学GitHub，不在聊天索取密码。
- 触屏对话r2：构建exit0，运行仍未通过。新增诊断定位原选项0的TMP rect.height=0，preferredHeight=11.59，text与预期一致但isTextOverflowing=true。实际截图里选项文字可见，因此此前泛称“裁剪”尚未证实；应检查原DialogBubbleWidth/布局容器的零高、可点击范围与44逻辑点要求，不能直接取消门禁。r2截图已查看，位于touch-choices-r2/touch-choices/choices-zh-1440.png。没有改原晋级数据/保存fixture。当前Windows包为r2；仅增加失败诊断，生产UI仍未修此问题。

## 2026-11-04 免费个人许可配置、云端预检成功与首次正式构建

- 用户回复“获取了”后，仅检查标准路径确认`C:/ProgramData/Unity/Unity_lic.ulf`存在；用官方`gh secret set UNITY_LICENSE`的文件标准输入直接上传，不把内容打印、解析或提交。用户在独立交互窗口通过CLI隐藏输入配置UNITY_EMAIL与UNITY_PASSWORD；三项名称均已在仓库Secrets列表确认。
- 辅助交互脚本在`../work/Configure-UnitySecrets.ps1`，没有凭据值，不属于Unity工程。窗口PID21460为用户交互窗口，完成后可自行关闭。
- 前一轮push会话51258已收终态：连接超时，123a3e9当时没有推送成功；本轮默认节点连接仍失败。实际DNS为20.205.243.166；官方meta声明的140.82.112.0/20内节点140.82.112.3经TLS验证可达。使用单次命令`git -c http.version=HTTP/1.1 -c http.curloptResolve=github.com:443:140.82.112.3 push origin master`成功推送123a3e9及c3f5ebb，没有改系统DNS/代理或Git全局配置。GitHub状态页同时报告Git Operations事故，不能把所有服务端登记延迟归因于本地DNS。
- c3f5ebb为workflow添加按mode/branch区分的run-name，actionlint通过。该次推送后工作流已登记为active，ID406245069；此前404问题已解除，无需重建仓库或公开资源。
- **已确认：**预检41724888383成功：<https://github.com/XZX317568/probably-stolen-ios/actions/runs/41724888383>。Ubuntu22.04取得固定Unity iOS镜像manifest，私有仓库/额度确认/三项Secret非空检查均成功，Unity与Xcode按设计跳过。证据`docs/evidence/ci-preflight-r1/run.json`与`image-manifest.json`。
- 首次正式build41725073375基于c3f5ebb启动：<https://github.com/XZX317568/probably-stolen-ios/actions/runs/41725073375>。仅手动运行一次，失败先分类，不自动重复触发。初始状态为预检通过、Unity job checkout中；下一条检查命令：`gh run view 41725073375 --repo XZX317568/probably-stolen-ios --json status,conclusion,jobs`。容器激活、IL2CPP、Metal、Xcode、IPA均不能以预检成功代替。
- P4对话布局继续定位但尚未修改：场景中3个普通对话选项根高20、上下padding各10，子TMP可分配高度因此为0；ContentSizeFitter仅水平PreferredSize、垂直Unconstrained。三个根localScale=2，y为-658/-698/-738，不能仅增加高度而不检查相邻选项重叠。电话对话也有同型组件。AdvancedContentSizeFitter不在这条选项布局链，不应为本问题全局修改它。原`$`选择数据告警仍需单独追溯，不新增假物品消警。
- **未通过：**正式build41725073375最终在Unity job退出125，明确错误为`docker: failed to register layer: write /opt/unity/Editor/libRL.so: no space left on device`。checkout成功，镜像各层下载完成，但解压失败；不是许可证、C#或IL2CPP错误。Unity未启动、无Unity导出日志，Xcode job skipped，未产生IPA。证据`docs/evidence/ci-build-r1/run.json`、`failed-sanitized.log`；诊断artifact只有README。不会原样重跑。
- 修复：仅在GitHub-hosted Linux runner验证环境后，移除明确不用的预装Android/.NET/Swift/Haskell/CodeQL SDK目录；保留Docker、系统Python/Node和checkout。记录清理前后磁盘、要求拉取前至少35GiB，将固定镜像完整pull独立为15分钟超时步骤，记录镜像展开大小和pull后磁盘。镜像/Unity版本不变，用户本机不执行清理。
- a5f7617通过actionlint并已推送。修正后的build41726629619已启动：<https://github.com/XZX317568/probably-stolen-ios/actions/runs/41726629619>。目前预检、checkout、SDK清理和完整镜像pull均成功，正在GameCI导出步骤；旧的磁盘解压失败已解除，仍需导出日志确认激活/导入/构建结果。不要再操作41725073375或重复触发新run。可读取`gh run view 41726629619 --repo XZX317568/probably-stolen-ios --json status,conclusion,jobs`。

## 2026-11-04 P4 对话选项真实触点与可视修复

- DialogChoiceBubble仅在触屏模式为原选项行计算非零文字高度、至少44逻辑点点击区和16逻辑点文字，按实际行高加8逻辑点间距排列，限定于原Canvas相机视口及safe area；不换按钮/回调/剧情。隐藏或退出触控时恢复原尺寸、坐标、字体大小和ContentSizeFitter设置。
- touch-choices-r3：Unity构建成功，Player PID13036 exit0/error0，三项选择布局、禁用项不执行、Continue不替代选择、选项1真实UGUI点击及day+7原回调均完成（中英×1440/1728）；但总门禁失败，因为切英文后原DialogueTMP及物品描述仍有中文，英文字体缺字。没有把行为检查通过冒充整体通过。
- FontLoader运行时将现有简体中文字体注册为TMP全局fallback，保留原角色的Western主字体，解决历史/物品描述/用户名称混排；未改字体图集或语言表，也没有清掉原文字掩盖缺字。touch-choices-r4 Player PID19372 exit0/error0，缺字告警已消失、测试通过，构建808179692字节/26.072秒。
- r4实际画面复查发现英文1728截图中的旧悬停物品tooltip覆盖后两个选项，测试此前未检查此视觉状态，因此r4仍不作为最终可视通过。修复ItemTooltipHandler：触控正在选择普通/电话对话分支时隐藏并不生成库存悬停tooltip，普通鼠标模式不变；新增生产tooltip窗口不可见断言。下一轮r5需要完整重跑并查看真实截图，不移动测试指针掩盖问题。
- r5未通过：新tooltip判断调用了电话管理器的IsChoice，但电话版方法不像普通对话版那样处理currentDialog=null，空闲电话产生NullReferenceException。新调用方已增加“当前电话对话非空”的实际前置条件，保留原业务方法及其他调用契约；修复后以r6重新验收。r5的589条异常和失败报告保留，不清日志冒充通过。
- **r6已确认：**Unity构建退出0（808180204字节、25.790秒），Player PID10584 exit0/errorCount0、无缺字告警。实际原始触点→统一输入→UGUI完成鉴定师3选项分支；资金0的接受选项不执行，Continue不隐式选项，选项1单击调用原回调使重试日为day2+7=9，现金和等级不变。中英×1440/1728四组文字不溢出，点击区至少44逻辑点、不重叠、无库存tooltip遮挡；4张实际截图全部已检查。测试先核对现有营业日档，fixture未保存。
- 成功证据`docs/evidence/touch-choices-r6`，构建/校验`windows-touch-choices-build-r6.json`、`unity-project-validation-touch-choices-r6.json`。r3–r5失败或未满足视觉条件的证据和原包保留。当前可执行包`build/windows-smoke/ProbablyStolenSmoke.exe`为r6。复现：`& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -TouchChoices -EvidenceDirectory '<新目录>'`。电话对话选择、高dpi与iPad硬件触屏仍未执行；原`$`物品告警仍在，没有新增假物品消警。
- 当前云端run41726629619使用a5f7617，不包含随后完成的这批P4修改；即使它产出IPA，也只是该旧提交的出包通路证据，不能替代最新候选包验收。当前不要另开重复build；先收取此run终态和过滤后的诊断，再按实际失败层修复/决定下一次候选构建。CLI watcher会话46940可继续收取；本地Unity/Player会话均已结束。

## 2026-11-04 第二次云端构建终态与iOS包版本修复

- run41726629619最终failure，Mac skipped；watcher46940已收终态。SDK清理使可用空间13G→38G，固定镜像展开9174274089字节，完整pull后可用30G；磁盘问题已解决。云端已实际完成Unity激活、iOS导入与C#编译、8607脚本引用/67prefab/2场景资源校验（0错误）、输入状态机8项和Addressables构建。
- 实际失败在iOS后处理`CheckShortBundleVersion`：`0.46D`含字母，不符合iOS数字包版本要求。BuildPlayer失败报告已生成（iOS/IL2CPP、693202371字节、382.255秒），不能把这一报告中的字节数当作成功Xcode工程或IPA。证据在`docs/evidence/ci-build-r2`；两份约9MB的完整shader worker日志仅保留本地并忽略提交，紧凑报告及过滤后的失败日志提交。
- `IOSBuildSetup.BuildIOS`现在使用生产版本作用域：安装包版本0.46.0，build number取正整数GITHUB_RUN_NUMBER（本地手动构建为1）。成功/失败均恢复原工程版本0.46D和原iOS build number；不修改业务存档版本或Windows包版本。非法版本提前被项目门禁阻断，不再等Shader编译后才失败。成品plist检查与IPA报告也核对/记录两项版本。
- 固定Unity执行`-batchmode -quit -nographics -buildTarget Win64 -executeMethod IOSBuildSetup.TestIOSPackageVersion`已exit0，生产作用域的成功/异常恢复检查通过；证据`docs/evidence/ios-package-version-smoke-r1.json`。这是Editor API检查，不代替新的iOS导出。下一候选应包含已推送的P4检查点3a63e7b及此版本修复；只针对已修原因发起下一次build。
- 补充：固定GameCI容器环境白名单不传GITHUB_RUN_NUMBER，因此workflow通过受支持的customParameters显式传入`-portBuildNumber ${{ github.run_number }}`；生产入口优先解析该参数并拒绝缺值/非法值，其次读取环境变量，本地默认1。原记录仅依赖环境变量的描述已被此实现取代。
- r2真实Unity检查使用`-executeMethod IOSBuildSetup.TestIOSPackageVersion -portBuildNumber 37`，exit0，实际版本0.46.0/build37，成功和异常均恢复原设置；证据`docs/evidence/ios-package-version-smoke-r2.json`。actionlint通过。远端master当前3a63e7b，fe7d99f上次push因Connection reset未到达；本次连同CLI修复一并推送，成功后才启动第三次正式构建。

## 2026-11-04 第三次正式候选构建

- `40f6fe8`连同`fe7d99f`已推送到私有origin/master，包含最新P4对话修复及iOS数字包版本/显式构建号修复。正式run：<https://github.com/XZX317568/probably-stolen-ios/actions/runs/41732164008>，source SHA `40f6fe864f8e839cb9dddbb80018dd4d4984185a`。预检成功，Unity job执行中；未重复旧候选。下一条命令：`gh run view 41732164008 --repo XZX317568/probably-stolen-ios --json status,conclusion,jobs`。本地CLI watcher会话82239，输出`../work/ci-build-r3-watch.txt`。
- 独立工坊选品仍受官方站点连接阻断：本轮请求官方toprated页（appid4348910）15秒连接超时，未得到排名或文件。未选择/下载/翻译内容，也未添加无内容的开关。该项不阻塞当前基础移植出包，最终目标仍保留工坊离线内容及逐项开关。
- 进一步定位：本机steamcommunity.com解析到31.13.95.48，替代本地解析也返回非Steam地址；官方GetPublishedFileDetails API对缺参探测有正常HTTP响应。未修改系统DNS/hosts/代理。为取得真实选品依据，新增独立只读`workshop-inventory.yml`，在既有GitHub Actions Ubuntu采集官方90日热门及全时期好评第一页、原HTML与公开条目详情；无Secret、无Unity、无模组下载/执行，5分钟上限，artifact保留1天。本地解析/完整性测试3项与actionlint通过，云端采集结果待验；不把采集脚本当作离线模组交付。
- **已确认：**第三次构建Unity job成功，真实iOS/IL2CPP导出报告Succeeded，版本0.46.0/build4、1088679155字节、741.051秒；预导入耗时另计。项目、输入状态机与本地化/Addressables门禁成功，Xcode工程tar已上传。证据`docs/evidence/ci-build-r3/diagnostics`，完整shader worker日志仍仅本地保留并忽略提交。macOS的Xcode16.2检查通过，目前正在ARM64 Release编译；尚无IPA。Xcode工程artifact正在下载到`../work/ci-build-r3-export`，会话35928。
- **工坊选品已取得有效依据：**独立采集run41735631867成功（https://github.com/XZX317568/probably-stolen-ios/actions/runs/41735631867），官方两榜各前30合并36条。已下载原HTML/详情；新增准确SSR查询解析，从app4348910、sort、page1提取条目及star_rating/total_votes，与旧采集ID和顺序全量核对一致。原数据与核对结果在`docs/evidence/workshop-inventory-r1`。评分不是好评人数，保留Steam原字段意义。
- 首批十项选择及真实状态见`docs/WORKSHOP-PORT.md`，包括好评榜1/2/3/4/5/7/8名及常用热门信息增强，不以简单显示功能替代扩展玩法。《物品详情》作者公开AGPL-3.0源码已克隆到`../work/workshop-sources/item-details`，固定ec5ec68dbbb006e9135cf05e1db9fc1c0184e4a7，已有简体中文和11语言；静态编译、全部Harmony生产入口适配仍待实施，尚未装入游戏。
- 新增仅手动的`workshop-content.yml`，使用Valve官方SteamCMD尝试匿名取得首选鉴定助手3828921912；不执行模组，无用户凭据，12分钟上限，artifact保留1天。先验证官方匿名下载是否可用再扩展其余条目；要求拥有游戏的登录时停止该路线而不绕过授权。actionlint和更新后的SSR解析/资料完整性测试3项通过，云端获取待运行。
- 工坊内容获取r1（run41737896538）未通过：Valve SteamCMD正常更新并连入Steam Public，但在匿名账号资料阶段`Waiting for user info...ERROR! (Timed out)`，尚未发起鉴定助手内容下载；不能据此判定需要购买或订阅权限。原日志及终态在`docs/evidence/workshop-content-r1`。下一次仅改用SteamCMD的TCP传输以区分连接传输问题，仍为匿名官方通路，不改登录与内容ID，不循环重跑默认失败。
- Xcode工程artifact已完整下载到`../work/ci-build-r3-export/xcode-project.tar.gz`，下载会话35928已exit0。主构建41732164008仍为macOS编译阶段；Unity成功的候选是40f6fe8，随后提交只改资料采集/文档，不混淆来源。

## 2026-11-04 首次Xcode编译终态与定点恢复

- 主run41732164008终态failure：Unity成功，macOS/Xcode16.2已编译并链接UnityFramework，最终仅CompileStoryboard失败：`LaunchScreen-iPad.storyboard: error: iOS 18.2 Platform Not Installed`，exit65。完整xcodebuild日志、build settings及xcresult在`docs/evidence/ci-build-r3/xcode`，run.json记录终态；没有IPA。不是C#编译错误，不更换Unity/Xcode或提高最低系统版本。
- 新增`prepare-xcode.sh`：切换到指定Xcode16.2并执行官方runFirstLaunch，记录SDK/runtime，在全量C++编译之前用真实iPad启动Storyboard执行ibtool；仅遇到上述明确18.2缺失错误时，用官方`xcodebuild -downloadPlatform iOS -buildVersion 18.2`补匹配平台并再次检查，其他错误直接失败。所有诊断always上传，不用`|| true`吞错。
- workflow增加仅手动`mode=xcode`与`export_run_id`，复用已成功Unity导出，不重复耗时导入。新增来源门禁：源run必须同仓库ios.yml、Unity job成功、artifact未过期；源提交必须是当前祖先且Assets/Packages/ProjectSettings无变更（含重命名前路径），比较列表不完整时拒绝。实际GitHub API已确认41732164008可复用，来源40f6fe864f8e839cb9dddbb80018dd4d4984185a/export4；来源校验单元测试与既有IPA检查5项通过，actionlint通过。成品报告区分sourceCommit与packagingCommit。
- 工坊官方获取TCP尝试r2（run41739948440）匿名登录/用户资料已成功，真正下载3828921912返回`Failure`，未取得文件。证据`docs/evidence/workshop-content-r2`。这只能证明该官方匿名请求未成功，日志未给出具体授权原因；不擅自宣称已下载或绕过访问条件。下一获取条件为用户通过官方Steam登录取得订阅文件，或取得作者公开发行包/源码；已有《物品详情》源码的静态适配可以独立继续。

## 2026-11-04 Xcode 定点恢复运行与作者源码快照

- 恢复 run [41740582360](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41740582360)，提交 `c59d0c2`，`mode=xcode`，复用成功导出 run `41732164008`。最新实时查询：preflight success、Unity 按设计 skipped；真实启动图预编译步骤 success，正在 `Compile device ARM64 Release without Apple developer signing`。启动图定点修复已有实际通过证据，设备编译及 IPA 仍待终态。不要重复 Unity 激活/导出。
- 原 watcher 会话 `67970`，输出 `D:/Documents/深空当铺/work/ci-xcode-r1-watch.txt`。查询命令：`gh run view 41740582360 --repo XZX317568/probably-stolen-ios --json status,conclusion,jobs`。下载产物时及时保存，artifact 保留一天。
- 完整作者源码快照已经放入 `ThirdPartySources/ItemDetails/`（116 文件，含来源记录，作者固定提交 `ec5ec68dbbb006e9135cf05e1db9fc1c0184e4a7`）。保留 AGPL-3.0、原测试、语言表和资源，无嵌套 Git，位于 Unity 导入路径之外。它本身没有启用模组，不改变正在构建的基础候选。详细范围、十项榜单与获取依赖见 `WORKSHOP-PORT.md`。
- 下一步：收取当前 Xcode 终态和产物；本地继续《物品详情》静态生命周期及全部生产入口适配，不能通过开启动态 Mod/Harmony 来接入 iOS。其他九项获取依赖、iPad 型号/系统/已有安装工具分别留给内容获取和真机阶段，不阻断本地适配。

## 2026-11-04 基础 IPA 成功与《物品详情》静态接入检查点

- **已确认：** run [41740582360](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41740582360) completed/success。真实启动图 ibtool 首次报 iOS 18.2 Platform Not Installed；官方 `xcodebuild -downloadPlatform iOS -buildVersion 18.2` 补齐 22C150 后预检及整个 Xcode job 成功。无需再次激活或重跑基础候选。
- IPA：`D:/Documents/深空当铺/build-delivery/base-0.46.0-4/ProbablyStolen-unsigned.ipa`，247,512,350 字节，0.46.0/build4，游戏源码 `40f6fe864f8e839cb9dddbb80018dd4d4984185a`，打包源码 `c59d0c245416671a0b592ad635f063ec3a46816d`。`docs/evidence/ci-xcode-r1/` 保留 run、IPA 校验及 Xcode/平台日志。ARM64、Bundle ID、iOS12、iPad横屏、13 bundle/catalog、ad-hoc 签名及 Payload 结构均通过。**该包不含本轮工坊；iPad 安装/游玩未执行。**
- 《物品详情》已有 75 个改写作者源码和 29 个明确生产方法/重载静态调用，保留全部功能算法及原 ModConfigWindow；无动态装载、Harmony Patch 或 IL 嗅探。生成器 `tools/StaticItemDetails` 可重复刷新包装并保留 PortOriginal 内原业务体，完整原始作者快照不改。
- **未通过的历史尝试：** `../work/unity-item-details-import-r1.log` 报 ContextMenuScan 不存在 `_patched` 与 C#10 委托推断；r2 因生成器失败仍启动 Unity、实际编译旧生成物，同样失败。生成器已修复并以退出码阻止失败后继续。
- **已确认：** 最新生成器成功（75文件/29契约），固定 Unity 的 `-buildTarget Win64 -executeMethod IOSProjectValidation.ValidateStructure` 真实导入及运行时/Editor 编译 exit0；日志 `../work/unity-item-details-import-r3.log`，结构报告 `Logs/structure-validation.json`。它不证明模组功能可用；UI、全量设置、生产 tooltip、禁用清理及持久化测试下一步执行。
- 外部依赖不变：其余九项尚缺作者源码/官方订阅文件；真机需用户提供型号、iPadOS 及已有安装工具。仅暂停对应工作，不创建空开关，不购买额度或修改设备系统。

## 2026-11-04 工坊 Windows 实际运行检查点（workshop-runtime-r6）

- **已确认：** BuildWindowsSmoke r7 Unity exit0；两次冷进程 PID26440 / PID6540 均 exit0、errorCount0。生产主菜单触点打开离线工坊、主开关即时启停、原完整23项/4组配置、中英文、触点修改并Apply写入JSON、重启保持主开关/真伪子开关，均通过。实际 GameItemElement.GetTooltip 真伪、plasma原初始化后的估价、子开关和主开关恢复原版、原鉴定面板芯片问题预填通过。加载前后核对原营业日档11个物品，测试fixture未保存。
- 实际中英文tooltip与中文设置截图已检查，文字可读、无缺字。英文截图保留运行中既有物品的原中文名称/描述，这是原对象创建时的语言；模组新增结论/按钮正确切英文，没有清除文字掩盖混排。
- r1–r5失败记录保留：r1 plasma fixture未调用原初始化；r2粮票fixture缺原feature；r3真伪关闭断言与独立hidden-truth选项混淆；r4/r5对已结束营业日的隐藏前台做悬停。最后通过原ShowFrontWindow展示未保存fixture并以实际形状命中，未改生产射线或取消断言。r6真实截图显示生产tooltip，不再把空画面当视觉证据。
- 源码适配生成器的29个原生产方法体已用Roslyn SyntaxFactory.AreEquivalent对cf1f6d7核对通过；报告item-details-original-bodies-r1.json。修正保留文件为真正被UnityLinker发现的Assets/iOSPort/ItemDetails/link.xml（同原meta一起移动）。
- 证据：docs/evidence/workshop-runtime-r6、windows-workshop-build-r7.json、unity-project-validation-workshop-r7.json；Unity日志../work/unity-workshop-build-r7.log。复现：`& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -Workshop -EvidenceDirectory '<新绝对目录>'`。
- **未执行：** 23项窗口后半段真实触屏滚动/编辑、双击鉴定与扫描及长按扫描的完整输入入口、机器/水/顾客提示/浮层关闭回归、工坊IL2CPP/Metal、新工坊IPA及真机。29个静态接点和上述通过不等于全功能验收。
- **智能排列源码已取得：** ThirdPartySources/SmartInventoryArrange，作者Nwflower公开固定35b69fde4670feb6c9c04de1de2dd3a9e37fc34f/1.0.1，FSL-1.1-MIT及上游MIT完整保留；Assets外未执行。其余八项仍缺源码/官方订阅文件。下一步在现有原生菜单/静态生命周期串行接入智能排列，保留后台纯托管求解、提交前复核和失败回滚；不可覆盖ItemDetails的ItemContextHandler接点。

## 2026-11-04 智能排列静态接入与 Windows 生产回归（workshop-smart-r7）

- **已确认（静态接入）：** 作者快照 `ThirdPartySources/SmartInventoryArrange`（Nwflower，固定提交 `35b69fde4670feb6c9c04de1de2dd3a9e37fc34f`，版本1.0.1，FSL-1.1-MIT＋上游MIT）经 `tools/StaticItemDetails/SmartArrangeAdapter.cs` 生成 21 个 `Assets/iOSPort/SmartArrange/Generated` 源文件，`directional21.json` 与两份许可放进 `Resources/PortMods/SmartArrange`。求解、快照守卫、事务提交/回滚与布局校验保留作者实现；无 Harmony、无运行时DLL、无IL嗅探。生成器本次报告 75 项物品详情源文件、21 项智能排列源文件、31 条显式生产 hook 契约。
- **已确认（编译与构建）：** 重新生成后固定 Unity 2021.3.45f2 真实导入与编译 exit0；`BuildWindowsSmoke` exit0，`windows-smart-build-r8.json` 记录 809,009,414字节、29.845秒，Mono2x、离线、独立存档域`ProbablyStolenPortTests/ProbablyStolen-WindowsSmoke`，构建后已恢复 company/product/API 设置（`ProjectSettings.asset` 无差异）。
- **已确认（生产回归）：** `docs/evidence/workshop-smart-r7`：两个冷进程 PID 23160 / 19136 均 exit0、errorCount 0，loadedMods=2，touchMode=true。流程走实际长按→原生排序窗口→真实射线点击新增行：五行原生菜单扩为七行；触点选中后后台求解器完成并改变fixture布局，物品实例/数量/ID/state/tag保持；结果通过原生掩码布局校验；固定物品模式下图钉物品姿态与标签不变；取消边界（求解中停用再启用）旧worker不得提交，停用即恢复原生五行并释放扩展，再次打开只附加一次。中文行 `preferred=120.01 row=131`、英文行 `preferred=161.12 row=172`，标签不裁剪；`smart-arrange-menu-zh.png`、`smart-arrange-menu-en.png`、`smart-arrange-result.png` 已实际查看。重启进程复核持久化开关，上一进程写入的禁用状态在冷启动被正确读取。
- **修复：** 英文标签在原生行宽内几乎贴边（161.12 对 166）。改为按 TMP 实际字体/内边距测量后预留6像素整行余量，窗口在英文下从166加宽到172，中文仍用原生131；不放宽裁剪断言，也没有改原表或调小字号。
- 复现：先 `& 'D:\Documents\深空当铺\work\tools\dotnet\dotnet.exe' run --project tools\StaticItemDetails -- '<repo>'` 重新生成，再构建 Windows 自测包，然后 `& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -Workshop -EvidenceDirectory '<新绝对目录>'`（智能排列检查随工坊流程串行执行，覆盖菜单、配置与两进程重启）。
- **未通过 / 未执行：** 智能排列的 IL2CPP/Metal 与 iPad 真机触屏（属于工坊版 IPA 与 P6）；真实大库存、多分类、旋转物品的求解质量与耗时；与《物品详情》之外的其余八项联动。当前通过只证明该模组在 Windows 生产入口可用，不证明已进入 IPA。工坊版 IPA 尚未构建，`base-0.46.0-4` 不含这两项内容。

## 2026-11-04 工坊版候选 IPA（0.46.0/build6，run 41762783713）

- **已确认（云端）：** 提交 `caf4f7082961f67dd89f6b75000bc7580167b5fa` 手动运行 build，[run 41762783713](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41762783713) 全绿：preflight、Ubuntu iOS 导出（IL2CPP，1089064181字节、585秒，0.46.0/build6）、Xcode16.2 设备 ARM64 Release、ad-hoc 签名与 IPA 打包均 success。Unity 侧工程校验 8607脚本引用/67prefab/2场景、输入状态机、本地化与 Addressables 构建全部通过；`0.46.0` 版本作用域与数字 build number 正常。
- **已确认（产物）：** `D:/Documents/深空当铺/build-delivery/workshop-0.46.0-6/ProbablyStolen-workshop-unsigned.ipa`，249,582,506字节，与云端 artifact 字节数一致。`docs/evidence/ci-build-r4/ipa-check.json` 记录：78个zip条目、顶层仅`Payload`、单`ProbablyStolen.app`、Bundle ID `com.qqg.probablystolen`、0.46.0/build6、最低iOS12.0、UIDeviceFamily=[2]、横屏左右、UIRequiresFullScreen=true、无`embedded.mobileprovision`。`Data/Raw/aa` 有 catalog 与 13 个 iOS bundle；`resources.assets` 内含智能排列 `directional21` JSON TextAsset 与《物品详情》简体中文语言表，说明两项工坊内容确实进入包体，而不只是工程里有源码。
- **证据留存：** `docs/evidence/ci-build-r4/run.json`、`diagnostics/`（Unity 校验、输入、本地化、AOT清单；完整shader worker日志按.gitignore不提交）、`xcode/`（build-settings、ipa-validation、xcodebuild.log、xcresult摘要、iOS18.2平台补齐日志）、`ipa-check.json`。云端诊断artifact下载曾在本机因TCP读超时中断一次，改用带重试的curl按artifact ID重下成功后校验字节数；这不是构建失败。
- **未通过 / 未执行：** iPad 安装与游玩、离线启动、20分钟稳定性（真机仍缺型号/iPadOS/现有安装工具）。语音以外的 IL2CPP/Metal 运行表现未验证：本次只证明编译、打包与资源入包。
- **已知遗留（非本轮阻断）：** `Data/Managed/Resources/0Harmony.dll-resources.dat` 仍在包内。静态适配后的作者代码仍用 `HarmonyLib.AccessTools` 做反射查成员（约25处），因此暂不能移除该DLL；没有任何运行时补丁调用。后续可把 AccessTools 换成普通反射并排除该DLL，减少包体与iOS风险，需另做回归。
- 下一步（用户未提供设备信息时）：继续本地可做的剩余入口验证，或按用户提供的安装条件进入 P6；其余八项工坊内容仍缺作者源码/官方订阅文件，不能凭空实现。

## 2026-11-04 工坊触屏剩余入口（workshop-scroll-r8）

- **已确认（设置窗口滚动）：** 23 项作者设置的内容高度 1773px，视口 741px；用真实触点从列表上部拖到底部（`0 -> 1031.69`），末项 `water_localization_fix` 滚入视口后点中并 `应用`，作者 JSON 写入正确，再点一次恢复原值。没有用 `verticalNormalizedPosition` 直接翻页来伪造滚动。
- **已确认（双击鉴定）：** 真实触点在同一件未拥有食品券上产生两次按下/抬起，原版 `ItemMouseDoubleClickHandler` 判为双击，走静态接点打开原生 `InspectionUIManager` 面板，`currentInspectingItem` 就是被点物品，芯片问题预填仍在。截图 `workshop-double-tap-*.png`。
- **已确认（双冷启动）：** `workshop` 与 `workshop-restart` 两进程均 exit0、errorCount 0，工坊主/子开关、智能排列与存档对比继续全绿。证据 `docs/evidence/workshop-scroll-r8/`；复现：`& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -Workshop -EvidenceDirectory '<新绝对目录>'`。
- **未执行：** 长按右键菜单里的「扫描」行（需要持有 `chem_scanner`/`xray_scanner` 等真实设备夹具）、双击扫描、机器/水/顾客提示的触屏回归、IL2CPP/Metal 运行表现、iPad 真机。
- **本轮无产品代码改动**（只扩展离线回归），因此没有重跑云端出包；`workshop-0.46.0-6` 仍是当前工坊版 IPA。下一版 IPA 会等到出现真实产品改动时再触发，避免空耗构建额度。
- **工坊内容阻断不变：** 本机 Steam 库没有 `4348910`（`librarycache`/`appmanifest` 均无），`steamapps/workshop/content` 也没有对应目录；订阅页面本身不会产生文件，必须先拥有并安装游戏才会下载订阅内容。其余八项仍需真实文件或作者公开源码。

## 2026-11-04 扫描行与双击扫描触屏回归（workshop-scan-r12）

- **已确认（夹具根因）：** 上一版夹具用 `DirectoryMaster.Create<GameItem>` 造 `chem_scanner`，`GraphUtils.EmporiumTryAdd` 因此放不进去——该工厂不写 `IS_OWNED_TAG`、不分配 uniqueId，商店网格按生产规则拒绝。改用生产工厂 `DirectoryMaster.Item(...)`（与原版 DebugPanel 的用法一致）后：扫描仪进主库存 24×10，药片进前台 18×4，均为游戏自身的放置结果。
- **已确认（右键扫描）：** 真实长按触点打开原生右键菜单，网格由 1×7 扩到 1×8，中文行「扫描」位于「固定」之前（`workshop-scan-menu-first.png`）。真实触点点击该行 → 原生 `ChemScannerUIManager` 打开并绑定被点的净水药片（`workshop-scan-result-first.png`，面板内为「净水药片 / 量：15.00 mL (100.00%)」）。
- **已确认（独立开关）：** 关闭 `context_menu_scan` 后行隐藏，菜单像素高度 150→131（8 行→7 行，无空行留白）；重新开启后行恢复；开启 `double_click_scan` 后双击该药片直接打开扫描面板（`workshop-double-tap-scan-first.png`）。
- **修正（测量方式，非产品代码）：** 原断言取 `window.handler` 的 RectTransform 高度，全是 0——右键菜单是 RenderHandler 像素网格，不是 UGUI 尺寸布局。改测 `GridPixelElement.heightPixels`，没有为通过而改菜单布局或生产逻辑。
- **已确认（双冷启动）：** `workshop` / `workshop-restart` 两进程均 exit0、errorCount 0，存档对比、智能排列、23 项作者设置与鉴定入口继续全绿；夹具收尾后 `GetAllOwnedItems()` 数量与开始一致，没有物品被留在存档里。证据 `docs/evidence/workshop-scan-r12/`；`workshop-scan-r11/` 保留首版部分通过的截图与高度测量缺陷。
- 复现：构建 Windows 自测包后 `& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -Workshop -EvidenceDirectory '<新绝对目录>'`。
- **未执行：** 机器/水/顾客提示的触屏回归、IL2CPP/Metal 运行表现、iPad 真机。
- **本轮只有离线回归代码改动，没有产品代码改动**，因此不重跑云端；`workshop-0.46.0-6` 仍是当前工坊版 IPA。

## 2026-11-04 用户确定设备和安装路线：LiveContainer＋SideStore

- 用户原话「装不了的就不装了，ipadair5，ipad os 27，用的是livecontainer+sidestore」。设备记为 iPad Air 5，系统版本27是用户提供值，未读取设备核实。以现有 LiveContainer＋SideStore 为安装路线，替代旧计划仅允许 TrollStore/AppSync 的约束；不改系统，不购买账号。
- 本轮范围：已接入的《物品详情》《智能排列》随 build6 交付候选，各有开关；其余八项未取得内容，跳过，不再阻塞安装。不要继续要求用户获取全部模组，也不伪造替代品。
- 已查询 LiveContainer 官方 README、app-crashes、app-settings、jit-less-mode-setup 及最新 release。官方对 iOS26.4+ 要求3.6.65+，当前稳定版3.8.0。游戏IL2CPP本身无需JIT；LiveContainer需要已有的无JIT签名配置正常。上述通用说明不证明本包在iPadOS27兼容。
- `docs/IPAD-INSTALL.md` 已给出私有 Actions artifact 下载、ZIP解压、LiveContainer＋号导入、横屏设置和失败分流；本机包仍为 `../build-delivery/workshop-0.46.0-6/ProbablyStolen-workshop-unsigned.ipa`。当前 artifact13293526356 未过期，仓库仍 private。没有为文档修改重跑云端构建。
- 本次重读IPA：0.46.0/build6、Bundle ID、ARM64头、仅iPad、左右横屏、UnityFramework、13 bundle、无profile均符合候选；实际249,581,558字节与随包ipa-validation.json一致。此前人工记录249,582,506字节有误，已修正ci-build-r4/ipa-check.json；历史段落保留并由本条更正。
- 设备工具返回devices=[]，**未执行**iPad导入、启动、存档与稳定性验证。下一步由用户在已有LiveContainer导入该IPA；若失败，收取实际错误和LiveContainer版本再定位，可在SideStore有空余名额时试同IPA直接侧载。
- 中断恢复：scratch-r3 Windows构建日志记录 `Build Finished, Result: Success` / exit0；随后运行被用户中断，证据目录只有期望存档和部分player.log，无PASS或终态报告，不能标通过。当前无Unity/ProbablyStolenSmoke进程。`OfflineWorkshopSmoke.cs` 的74行未提交改动保留，scratch-r1/r2/r3和scan-r9/r10目录保留；本次文档提交不混入这些改动。r2已有通过证据；r3只为截图移开指针而重跑，未完成，不应触发另一轮全量云端构建。
- 文档本地提交 `e1a966b` 已完成；推送固定IP和默认解析两条HTTPS路径均返回 `Recv failure: Connection was reset`。远端仍为 `395dbf5`，后续网络恢复后执行 `git push origin master` 即可；现有 build6 artifact 不受影响。

## 2026-11-04 真机首启失败：main returned 0

- 用户截图 `D:/tmp/codex-clipboard-a83a539e-54c5-4109-b630-480726853822.jpg`：LiveContainer 显示“App 已被终止 / App returned from its main function with code 0”。安装导入已尝试，首启**未通过**；不再写成“完全未执行安装”。
- 读取本机build6 IPA：主程序69,744字节，UnityFramework128,765,104字节，均ARM64；framework Info.plist主类为UnityFramework，主程序rpath为`@executable_path/Frameworks`，未发现主程序/框架/plist缺失。旧成功导出的MainApp/main.mm通过NSBundle加载框架并调用runUIApplicationMain；如果获取的实例为nil，原入口可静默return0，但尚无设备日志证明发生在此处。不能凭截图硬改路径或删工坊。
- 官方仓库issue1171有完全相同错误，报告者于2026-02-21明确说明关闭“以多任务模式启动”后恢复。官方docs/guides/multitask确认入口为Settings→Multitask→Auto Launch in Multitask Mode。优先验证这个可逆设置，`IPAD-INSTALL.md`已加入准确操作。
- 下一步：用户在LiveContainer设置关闭自动多任务，以普通Run启动；如仍失败提供LiveContainer版本及复制的错误，必要时同IPA在有空位的SideStore直接侧载区分。设备工具仍devices=[]，本地不能代点。没有证据支持代码修复前不花额度重建IPA；未改生产代码。

## 2026-11-04 用户确认真机已可游玩

- 在提供关闭LiveContainer自动多任务、普通Run启动步骤后，用户明确回复“可以玩了”。记为**已确认（用户反馈）**：现有build6在iPad Air 5 / 用户提供的iPadOS27 / LiveContainer＋SideStore环境已能启动并游玩。未独立读取具体设置，不能把推测的加载失败写成已证实根因。
- 原main returned0启动阻断已解除，期间没有代码改动或新IPA，不再要求重复导入、切换SideStore或重建。
- **未执行专项验收：** 保存后结束进程再继续并核对日期/资金/背包、完整营业日和全部触屏操作、软键盘、离线冷启动、后台恢复、连续20分钟稳定性。优先让用户正常游玩后确认保存冷重启；“可以玩了”不替代上述逐项证据。

## 2026-11-04 海森堡移植署名

- 用户在保存/重启/日期资金背包核对步骤后回复“都正常”，build6记录为用户反馈的游玩和存档冷重启通过；专项20分钟、软键盘等不由此推定。
- 用户要求移植署名“海森堡”。主菜单已有版本标签下新增“iPad 移植：海森堡”，仅iOS/离线自测构建启用，保留原制作人员名单、版本和语言字体切换；不接收射线，使用原标签布局。BUILD_MARK=20261104-heisenberg1。
- Windows BuildWindowsSmoke真实构建成功，双语菜单截图已查看，署名完整、无缺字、不覆盖按钮；新游戏进入InventoryScene，runtime.json errorCount=0。证据docs/evidence/heisenberg1，Unity日志../work/unity-heisenberg1.log。复用现有OfflinePlayerSmoke -port-smoke-report -port-smoke-new-game -port-touch-preview，不另建测试框架。
- 新署名IPA待用户下一次明确要求构建（Assets已改变，不能复用旧Xcode导出）。构建前的11月GitHub usage快照为Linux102分钟、macOS68分钟、netAmount均0；下次需复核，不购买额度。

- 署名源码已推送 `f6c2a51`，随后文档提交为`b3a9dcc`。run [41797316932](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41797316932) 因用户要求停止自动构建而取消，最新查询为`completed/cancelled`；没有build7 IPA。继续使用已取得用户真机反馈的build6，该IPA尚不含海森堡署名。

## 2026-11-05 暂停编译与原游戏公开分享研究

- 用户明确要求只在其说“构建”后再编译。此前已只读查询run7取消终态；本次核对官方条款并修改文档，没有启动Unity或任何本地/云端编译。
- 用户最新要求“模组那些不用管，就管游戏的就行”，本次仅收窄发布授权研究和说明；现有包、源码及模组开关保持原状。
- 已确认Steam商店开发者Questing Goose Studio、发行商tinyBuild；已读取tinyBuild官方使用条款与视频政策。视频政策附带署名等条件，不是游戏包再分发许可。完整IPA/还原源码尚无已核实的公开发布授权。
- `PUBLIC-SHARING.md`现在只记录原游戏本体的分享边界、非官方署名、可复制的进度展示文案、取得许可后的发包模板和授权询问信草稿。只写草稿，未向第三方发送、未公开仓库或安装包。
- 下一步：用户可选择先展示进度，或确认后发出授权请求；收到明确许可后按其范围准备公开材料。后续构建另等用户指令。现有`OfflineWorkshopSmoke.cs`与scratch/scan证据的未提交修改继续保留，不混入此项研究。

## 2026-11-05 免费学习用途、侵删与支持正版说明（portnotice1）

- 用户要求“加个免费、学习用途、侵删，然后呼吁他们支持正版，做出来”。沿用此前明确的暂停编译要求，本次只实施源码和文案，不将“做出来”视为启动构建指令。
- **已确认（源码）：** `CreditsUI.BuildSections` 在离线移植构建下先调用 `BuildPortNotice`，在现有制作人员滚动窗口顶部展示海森堡非官方移植署名、原作开发与发行、免费个人学习交流用途、支持正版及Steam商店地址、侵删联系原发布平台的说明。中文与其他语言分别使用中文和英文文案，复用原字体、滚动布局、关闭入口；原制作人员名单保留。普通桌面模式不显示该新增区块。
- **已确认（文案）：** `PUBLIC-SHARING.md` 同步上述说明；`RELEASE-NOTE.zh-CN.md` 提供独立可复制的发布正文，保留原作归属、正版链接与海森堡署名。文案没有宣称已获官方授权。
- 源码标记更新为 `20261105-portnotice1`。文档及代码差异执行 `git diff --check`；未修改既有 `OfflineWorkshopSmoke.cs` 和前轮测试证据。
- **未执行：** Unity导入、C#编译、Windows/iOS构建、中英文及iPad画面检查、公开上传或向第三方发送消息。现有可玩包仍是0.46.0/build6，既不含海森堡新署名，也不含本次说明。
- 下一步：仅在用户明确要求构建后，验证制作人员入口、中英文换行与滚动、原名单和关闭返回，再按构建路线出包；当前不启动这些检查。

## 2026-11-05 首次启动移植说明（portnotice5，本批已授权构建）

- 用户明确要求“构建，联系方式是l3123109756@gmail.com”，随后纠正说明位置并选择“第一次打开游戏时弹窗”。本批继续Windows验证、私有推送和Actions；以后新批次仍等明确构建指令。
- **已确认（产品）：** 新增`PortNoticeUI`，在原欢迎界面关闭后显示独立模态说明，包含海森堡署名、原作开发/发行、免费个人学习交流用途、支持正版及Steam地址、侵删和邮箱。确认写入ES3独立设置键`portNoticeAcceptedVersion=1`，不改存档槽位；中英文随现有语言设置切换。主菜单旧署名保留，`CreditsUI`与HEAD无语义差异，原制作人员名单未添加说明。
- **已确认（Windows）：** Unity2021.3.45f2真实构建成功，`../work/unity-portnotice5.log`末尾exit0；`docs/evidence/portnotice5/windows-build.json`记录809,034,174字节、29.96秒。PID31388首启与PID30812冷重启均exit0、errorCount0、errors=[]，分别到达`new-game-initialized`与`notice-restart-verified`。首启1440×1080（4:3）中英文文字不裁剪，截图均实际查看；注入触点走生产输入桥/UGUI，确认、原制作人员打开关闭通过；确认后同进程与冷进程均不再弹窗。
- **诊断与限制：** portnotice3在实际1920×1080通过，portnotice4首次4:3运行的按钮点击计数为0；保留失败证据。portnotice5只加射线/焦点诊断后相同4:3位置通过，首命中`button_continue`、`LetterboxUICamera`、focused=true，未据一次失败修改全局输入或坐标。此前失败根因未确认，iPad新弹窗硬件触点待实测；不能声称已修复失焦或证明全部设备行为。
- 本批尚未生成新IPA，旧可玩包仍build6。原始游戏及AssetRipper基线只读；既有`OfflineWorkshopSmoke.cs`74行改动和工坊中间证据不混入提交。
- 复现首启：构建后运行`build/windows-smoke/ProbablyStolenSmoke.exe -screen-fullscreen 0 -screen-width 1440 -screen-height 1080 -port-smoke-report -port-smoke-new-game -port-smoke-notice -port-touch-preview -logFile <新的日志绝对路径>`；进程退出后复制独立存档域`PortSmoke`本次新文件。再以`-port-smoke-notice-restart`替换`-port-smoke-notice`启动第二个冷进程。首启夹具仅删除独立Windows自测域的说明确认键。
- 下一步：提交本批文件，push私有master，手动运行`gh workflow run ios.yml --repo XZX317568/probably-stolen-ios --ref master -f mode=build -f budget_confirmed=true`。11月额度实时查询Linux120分钟、macOS68分钟，netAmount均0；无运行中任务，不购买额度。Assets已变，不复用旧Xcode导出。

## 2026-11-05 首次启动说明 IPA 已交付（0.46.0/build8）

- **已确认（云端）：** 产品源码`9e5a299afefcd3e63018b34c3cd31e99f40545dc`私有推送后运行[run41998620852](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41998620852)，2026-11-05 10:04:40 UTC终态`completed/success`。preflight、Unity与Xcode均success；Unity job28分51秒，Xcode job36分44秒（其中编译19分30秒）。没有为文档更新再次构建。
- **已确认（Unity）：** iOS/IL2CPP/离线、0.46.0/build8，导出1,089,065,021字节，BuildPipeline636.794秒；结构8607脚本引用/67prefab/2场景、errors=[]；本地化14集合/11Locale/154表；8项输入状态机断言通过。状态机报告`productionPlayerVerified=false`仅说明它是单元入口，Windows真实触点证据另在`portnotice5`。
- **已确认（产物）：** `D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-8/ProbablyStolen-unsigned.ipa`，249,589,359字节，与云端`ipa-validation.json`一致。私有[artifact13405746422](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41998620852/artifacts/13405746422)仅保留1天，过期后使用本机副本。ZIP共78条目、顶层仅Payload、单ProbablyStolen.app；Bundle ID`com.qqg.probablystolen`，仅iPad、最低iOS12、左右横屏、两个ARM64 Mach-O、无profile、13个iOS Addressables bundle。云端完成ad-hoc签名与严格校验，无Apple开发者签名。
- **已确认（内容入包）：** 本地CRC与plist/程序头检查通过；`global-metadata.dat`内确有`iPad 移植说明`、`l3123109756@gmail.com`、`20261105-portnotice5`与`portNoticeAcceptedVersion`。首次弹窗、主菜单海森堡署名与原制作人员名单保留对应此源码，不再拿旧build6冒充新说明已交付。
- **证据：** `docs/evidence/ci-build-r5/run.json`、`artifacts.json`、`ipa-check.json`、`diagnostics/`、`xcode/`（build-settings、ipa-validation、xcodebuild.log及xcresult）。普通`gh run download`下载诊断成功，大IPA下载无进展后停止本地下载器，改用官方artifact重定向与8路HTTP Range继续取同一文件，按完整ZIP/CRC核验；云端未重跑。一次性下载及核验脚本在`../work/download-portnotice-artifact.py`和`../work/verify-portnotice-ipa.py`，不含硬编码凭据。
- **未通过：** 本批没有尚未解决的编译或打包失败。portnotice4的Windows一次点击计数0仍保留历史失败记录，根因未确认；portnotice5同位置真实触点已通过，不据此宣称硬件问题已修复。
- **未执行：** build8在iPad上的更新安装、首次弹窗硬件点击、确认后重启与原存档核对；20分钟、软键盘、离线和后台专项仍待真机。build6的用户游玩/存档反馈不扩展到build8。
- **下一步（用户）：** 先保存并退出，按`IPAD-INSTALL.md`备份现有容器数据，导入build8并选择替换现有游戏、沿用原容器；确认弹窗后继续原存档，再退出重开确认不重复弹窗。旧build6 IPA保留恢复，不先卸载或清理数据。后续新批次仍等用户明确要求构建；仓库保持私有，未对外发包或发送邮件。

## 2026-11-21 Rev16 IPA 已交付（0.46.0/build12）

- 用户提供 `Probably Stolen-v100-REV16.zip`，要求更新移植版、模组可独立开关并交付 IPA；本批必要编译和 Devin Mac Free 均已授权。产品提交 `504263f7472ed50c7f61d34ae95d3013a3bd7c53` 已推送私有 master。
- 已同步 Rev16 游戏代码与资源，保留原存档身份、海森堡署名、首次说明和确认键。七项模组实际接入；另外 179 个模组 ID 尚未移植，见 `REV16-UPDATE.md`。
- 本机 Unity 2021.3.45f2 / IL2CPP 导出成功。通过 `D:/Documents/ps-ios-rev16` 英文联接规避中文路径短文件名冲突；15 个分块传至指定 Devin Mac，Xcode 26.6 / SDK 26.5 的 Release/iphoneos/arm64 编译一次通过，未修改导出工程兼容代码。
- IPA：`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-rev16-1/ProbablyStolen-Rev16-build12-unsigned.ipa`，250,659,636 字节。Mac 严格 ad-hoc 签名检查和本机 ZIP CRC/plist/ARM64/13 bundles/Rev16 与模组元数据校验通过；无 Apple 开发者签名，沿用已有 LiveContainer 导入流程。
- 七项工坊实际功能在 `rev16-workshop-r8b/workshop/` 通过，冷重启选择和设置持久化在 `rev16-workshop-r8c/workshop-restart/` 通过。历史注入触点计数 0 的间歇失败未确诊；最终保持原中心点、真实输入链及单次点击断言。测试诊断只影响 Windows 夹具，未改变已打包 iOS 产品。
- 旧 Rev6 存档升级及 Rev16 营业日保存、冷进程重读已通过；build12 的 iPad 安装、原存档与硬件触屏尚未执行。统一交付核验记录：`docs/evidence/rev16-ipa/acceptance.json`。
- 下一步为设备使用：保存退出、备份原容器、导入 IPA 替换现有游戏并沿用原容器，核对日期/资金/背包和重启后模组开关。旧 IPA 保留；回退使用更新前存档备份。
