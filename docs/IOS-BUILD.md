# iPad 移植构建指南

**执行前提：只有用户明确要求“构建”后，才运行本指南中会编译、导入Unity、构建资源或出包的命令。2026-11-05用户已授权本批次构建，并提供联系邮箱l3123109756@gmail.com；20261105-portnotice5首次启动弹窗已通过Windows双语4:3及冷重启验证，原制作人员名单保持原样。此前署名版run41797316932已取消，没有build7 IPA。以后新批次仍等明确指令。**

## 当前能做什么

**当前安装候选为 0.46.0 / build 8**，新增首次启动移植说明：海森堡署名、免费学习交流用途、支持正版、侵删及邮箱`l3123109756@gmail.com`，确认后不再自动出现，原制作人员名单保持原样。继续包含可独立开关的《物品详情》《智能排列》。[run41998620852](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41998620852)的Unity导出、Xcode16.2设备ARM64编译与打包均已成功，源提交`9e5a299afefcd3e63018b34c3cd31e99f40545dc`。新包已下载至`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-8/ProbablyStolen-unsigned.ipa`，249,589,359字节；ZIP/CRC、plist、双ARM64头、13个本地bundle及IL2CPP元数据中的说明标题/邮箱/确认键均已核验。证据在`docs/evidence/ci-build-r5/`。

用户的实际设备是 iPad Air 5，系统自述 iPadOS 27，使用 LiveContainer＋SideStore；按 [iPad 安装说明](IPAD-INSTALL.md) 保留数据并更新。**build8真机待确认**。此前build6已由用户确认普通启动可玩、保存退出重进和日期/资金/背包核对正常，旧包保留恢复。其余八项未取得内容，本轮跳过。下文build4是基础归档。

工程已建立本地 Git 恢复基线，核心包版本已固定，第一批 DLL 脚本引用已迁移。
**基础 IPA 已生成并下载：** [成功构建 41740582360](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41740582360)，安装包版本 **0.46.0 / build 4**，位置 `D:/Documents/深空当铺/build-delivery/base-0.46.0-4/ProbablyStolen-unsigned.ipa`（247,512,350 字节）。它复用 run 41732164008 的 Unity 导出（游戏源码 `40f6fe8`），打包源码 `c59d0c2`。Xcode 16.2 的设备 ARM64 Release、iPad/双向横屏/iOS 12.0、主程序和 UnityFramework ad-hoc 签名、13 个本地 Addressables bundle、catalog 与 Payload 结构检查均通过。证据在 `docs/evidence/ci-xcode-r1/`。该包无 Apple 开发者签名，供已有 TrollStore 或越狱/AppSync 环境使用；**不包含正在适配的工坊内容，尚未在 iPad 安装和游玩验收**。Windows 已有完整触点营业日、鉴定师对话选择及存档冷重启证据，不能代替 iPad 硬件触屏、软键盘或 Metal 画面验收。最新进度见 `docs/HANDOFF.md`。

本机使用 Unity **2021.3.45f2 (88f88f591b2e)**：

```powershell
$project = 'D:\Documents\深空当铺\ios-port'
$unity = 'D:\Documents\深空当铺\work\Unity2021\Editor\Unity.exe'
```

2026-11-03 用户完成 Hub 登录后，本机许可已支持真实导入和资源构建。
不要在聊天或脚本中填写密码；不要关闭 2FA。本机许可成功不等于 CI 容器激活成功。

## 激活后的第一步：导入与结构验证

首次导入已由 Unity 下载固定包并生成 `Packages/packages-lock.json` 与缺失 `.meta`。
保留所有原有 `.meta`；不要手工伪造 package lock 或批量重建 GUID。

```powershell
$log = 'D:\Documents\深空当铺\work\unity-structure-validation.log'
$process = Start-Process -FilePath $unity -WindowStyle Hidden -PassThru -ArgumentList @(
  '-batchmode', '-quit', '-nographics', '-projectPath', ('"' + $project + '"'),
  '-executeMethod', 'IOSProjectValidation.ValidateStructure', '-logFile', ('"' + $log + '"'))
$process.WaitForExit()
$process.ExitCode
```

导入/编译错误先修复；方法尚未执行不能记作验证通过。结构报告写入工程的
`Logs/structure-validation.json`。14 个损坏集合已通过官方 loose-table API 重建，
空 GridlySettings 已证明无资产及代码引用后隔离。当前结构校验为 0 错误。
PowerShell 启动 GUI 编辑器时要使用上面的等待方式，不能把启动器的返回码当成 Unity 构建结果。

本地化已有 14 集合、154 语言表、11 Locale；179 对副本全文等价验证后归并，
原 SharedData 标识、条目、Smart String 元数据均保留；中文 Dialogue 仍为 2,448 条。
`IOSLocalizationRecovery.BuildAndValidateContent` 可校验结构并重新构建当前目标的本地化资源。
`IOSLocalizationSmoke.Run` 是实际 packed-bundle PlayMode 检查，启动时不要加 `-quit`，完成后自动退出。
该运行检查已通过：实际新 bundle 的 154 表 / 53,574 条记录与源数据一致，11 Locale 及中英文参数文本通过。
为修复旧运行时 Burst DLL 引发的原生崩溃，额外固定 `com.unity.burst 1.6.6` 和
`com.unity.mathematics 1.2.6`，只隔离明确被替代的七个 DLL/meta。不要升级到 1.8.18：
旧插件使用的 ILPP 入口在该版会抛 `NotImplementedException`。详见交接记录的失败与修复证据。

`IOSBuildSetup.ValidateProject` 是包含资源检查的构建门禁，2026-11-04 在 Windows 目标实际执行为 0 错误。
它检查包、场景顺序、脚本引用与 Missing Script、重复 GUID、占位 Shader、旧 Windows Addressables、字体图集/材质/尺寸/动态格式、1301个原Resources Sprite路径映射，以及15张掉落表97条原始记录的完整字段和引用。
这仍不替代字体/手势/存档/真机验收。

## 资源渲染检查

23 个剩余占位 Shader 已恢复（5 个自定义、18 个 EPOOutline）；保留此前恢复的 TMP、后处理和 ComputeShader。
以下入口在独立 batch Editor 中实际调用生产 Shader、材质或渲染链并保存 PNG。需要 GPU，**不加 `-nographics`**：

```powershell
$log = 'D:\Documents\深空当铺\work\unity-font-smoke-next.log'
$process = Start-Process $unity -WindowStyle Hidden -PassThru -ArgumentList @(
  '-batchmode', '-quit', '-force-d3d11', '-projectPath', ('"' + $project + '"'),
  '-executeMethod', 'IOSFontSmoke.Run', '-logFile', ('"' + $log + '"'))
$process.WaitForExit()
$process.ExitCode
```

- `IOSCustomShaderSmoke.Run`：真实刮擦绘制方法、灰度/裁剪、顾客剪影、Camera GrabPass 模糊。
- `IOSOutlineShaderSmoke.Run`：真实 Outliner 的 cutout、深度、信息缓冲、膨胀、模糊、填充和障碍物。
- `IOSFontSmoke.Run`：FontLoader 的中英文全部角色选字、动态新增字形、fallback、富文本、描边和 RectMask2D。

证据分别在 `docs/evidence/custom-shaders`、`outline-shaders`、`fonts`。
字体测试克隆实际资产及其图集，避免把测试字符串烘焙回生产资产。
两张缺失图集已从现有源恢复为原 4096/512 尺寸；十张现存动态图集改为 Alpha8，未缩小、未重烘焙已有字形。
31 份其他字体的原字形/字符/坐标与图集引用有完整对比记录；无字体源的静态资产保持原文件。
`IOSFontRecovery.Validate` 已接入构建门禁。恢复命令不是每次构建步骤，不要重复重烘焙。
桌面 GPU 检查不能替代 iOS Metal 或实际游戏界面验收。

## Windows 自测入口

2026-11-04 已用固定 Unity 实际生成并运行 Windows x64 / Mono 自测包。
此入口单次定义 `PORT_OFFLINE_DESKTOP`，与 iOS 使用同一离线平台策略：禁用 Steam、Analytics、外部 DLL Mod/Harmony、HotReload及桌面外链，不改变普通桌面/Editor的行为。
真实菜单、中英文切换、新游戏配置按钮及InventoryScene初始化已运行；后续独立Player已通过完整触点营业日及保存冷重启。各项复现入口见下文；这不替代iPad真机验收。

```powershell
$log = 'D:\Documents\深空当铺\work\unity-windows-smoke-next.log'
$process = Start-Process $unity -WindowStyle Hidden -PassThru -ArgumentList @(
  '-batchmode', '-quit', '-buildTarget', 'Win64', '-projectPath', ('"' + $project + '"'),
  '-executeMethod', 'IOSBuildSetup.BuildWindowsSmoke', '-logFile', ('"' + $log + '"'))
$process.WaitForExit()
$process.ExitCode
```

输出为 `build/windows-smoke/ProbablyStolenSmoke.exe`。
构建期间使用 `ProbablyStolenPortTests / ProbablyStolen-WindowsSmoke` 独立存档域，
随后在 `finally` 中恢复原 company/product/API 设置。不得拿原 Windows 游戏存档做破坏性测试。
已有输出目录非空时入口会停止；先归档上次构建，不自动递归删除。
报告写入 `Logs/build-StandaloneWindows64.json`；已核对成品 `ProbablyStolenSmoke_Data/app.info` 的独立存档域。
构建后再次验证字体资产，防止 TMP 预构建清理造成图集/字形表不一致；恢复图集已关闭这一自动清理选项。

### 独立进程存档回归

```powershell
& "$project/tools/Test-OfflinePlayer.ps1" `
  -EvidenceDirectory "$project/docs/evidence/offline-save-$(Get-Date -Format yyyyMMdd-HHmmss)"
```

脚本串行启动三个真实Player进程：新游戏并保存两次、冷启动读最新、冷启动读历史。
通过现有新游戏/LoadGameUI按钮绑定及真实SaveGame/LoadGame运行，比较11库存完整节点（包含数量、位置、旋转与翻转）、资金、日期、剧情和设置；只在独立存档域创建测试槽，不删除原存档。
测试fixture放置3件原规则允许的独立垃圾物品，不能伪造原版不允许的堆叠。日志、截图、差异与进程退出码写入新证据目录；任一步失败停止。
`-ResumeLoad`仅适用于前次新建/保存已通过且该独立域fixture仍在的情况；它复用前次expected记录，只重跑两个冷启动读取，不生成新槽。
UI自动运行调用真实控件listeners，**不代表鼠标物理点击或触控通过**。正常启动不带测试参数时不会自动操作或写测试fixture。

### 完整营业日与议价布局回归

```powershell
& "$project/tools/Test-OfflinePlayer.ps1" -BusinessDay `
  -EvidenceDirectory "$project/docs/evidence/business-day-$(Get-Date -Format yyyyMMdd-HHmmss)"
```

从生产新游戏入口进入第一天，操作卷帘门和铃、推进真实对话、用生产库存放置规则移物，调用交易平板实际按钮买入/卖出，再用睡袋及营业结算按钮进入第二天。结算入口自动保存后，只记录期望值，不额外保存掩盖失败；随后新进程从LoadGameUI读取并核对11库存、资金、日期、剧情和设置。

已有成功的营业日fixture时，可单独检查议价窗口：

```powershell
& "$project/tools/Test-OfflinePlayer.ps1" -BusinessDay -ResumeLoad -BargainLayout `
  -EvidenceDirectory "$project/docs/evidence/bargain-layout-$(Get-Date -Format yyyyMMdd-HHmmss)"
```

该模式先验证原存档，再设置**不保存的议价解锁/卖家布局fixture**，经交易平板议价按钮展开面板，检查1920×1080、1440×1080、打开期间变更尺寸及原有1/0.5/0.75倍缩放。断言双窗口在当前UI相机视口内、声望图标按可见TMP文字宽度对齐，最后切换关闭。不是自然推进到第八天或触屏交易的证明。

### 存档反射与 AOT 保留

`IOSSaveAot.Generate`依据真实ES3成员选择规则，从PlayerStore、StoreStation、存档预览/历史/索引根展开类型图，并补充JsonUtility物品节点字段。输出：

- `Assets/iOSPort/link.xml`：精确数据字段、属性、构造器及实际ES3序列化器；不保留整个游戏程序集。
- `Assets/iOSPort/Scripts/SaveAotHints.cs`：闭合泛型集合的IL2CPP代码生成提示，无运行时调用。
- `Logs/save-aot-inventory.json`：类型、集合与计数证据。

固定Unity执行 `-batchmode -quit -nographics -projectPath <工程> -executeMethod IOSSaveAot.Generate -logFile <日志>`，审查生成差异并提交。正式ValidateProject检查生成物是否与当前字段图一致，过期即阻断；正常构建不自动重写它们。跨平台比较规范化换行，避免Windows/Linux误报。

当前为53个数据类型（含2个所需BCL类型）、659字段、3属性、32个闭合集合、14个ES3序列化器。保留ValueTuple日志字段与旧StoreEvent空Action字段；不改存档格式或业务字段名。**已通过Unity导入/Windows编译，IL2CPP实际执行仍未验证**，需在iOS包中重复保存/冷重启回归。

### 资源恢复入口不是日常构建步骤

- `IOSSpriteResources.Rebuild`：从已核实的`docs/evidence/resource-sprite-map.json`生成Unity原生引用资产。正常构建只Validate，无需原Windows文件。
- `IOSLootValidation.Validate`：核对Unity实际读取的所有掉落字段和引用，对照`docs/evidence/loot-recovery.json`。不以空表、等概率或禁用警告代替恢复。
- 原始提取工具`Build-ResourceSpriteMap.py`和`Recover-LootTables.py`只在重新提取证据时使用。后者使用原DLL元数据解析泛型字段，遇到现有不同数据拒绝覆盖。不要每次构建重放迁移。
- SpriteDict残留6个空条目、2个重复键已核实来自原Windows场景，保留原数据。实际业务命中这些头像的行为仍需随核心循环检查。

## iOS 导出入口

固定配置：iPad、ARM64、IL2CPP、Metal、最低 iOS 12.0、左右横屏自动旋转、
Bundle ID `com.qqg.probablystolen`、低裁剪。
仅iOS安装包使用数字版本`0.46.0`，CI通过`-portBuildNumber <github.run_number>`显式传入构建号（固定GameCI容器不传同名环境变量；本地手动导出默认1）；导出成功/失败后均恢复工程原版本`0.46D`。原版数据及Windows版本不随之更改。

在安装了匹配版本 iOS Build Support 的环境中，**启动时就指定 iOS**：

```text
Unity -batchmode -quit -nographics -projectPath <工程> -buildTarget iOS
      -executeMethod IOSBuildSetup.BuildIOS -logFile <日志>
```

入口验证工程、构建当前目标的 Addressables，然后导出 `build/ios/UnityProject`。
Addressables 采用包的默认 `Local.BuildPath` / `Local.LoadPath` 模板，构建失败中止。
必须先恢复本地化集合、Addressables 分组与本地内容；把表放入 Resources 并不能自动完成运行时本地化配置。

## 云端路线：已有成功出包，下一次等用户指令

目标为 **Ubuntu 22.04 + GameCI v4 导出 → macos-15-intel + Xcode 16.2 编译打包**。
Unity 的 Xcode 工程导出不要求自备 Mac；最终 Xcode 编译在 macOS runner 进行。

`.github/workflows/ios.yml` 已改为三段：轻量预检 → Ubuntu Unity导出 → macOS Xcode编译。
仅手动触发。`mode=preflight`只检查固定镜像和Secrets是否存在；`mode=build`才尝试激活/导出。
两种模式均需`budget_confirmed=true`，先检查当前额度；不购买额度。

私有仓库：https://github.com/XZX317568/probably-stolen-ios 。用户已授权推送；编译授权已更新为“等明确要求构建”。基础版build4与工坊版build6均成功，最新状态见HANDOFF。
固定Unity镜像：`unityci/editor:ubuntu-2021.3.45f2-ios-3`；GitHub Ubuntu已成功读取其manifest，本地连接超时不代表标签不存在。
固定Xcode路径：`/Applications/Xcode_16.2.app/Contents/Developer`，runner为`macos-15-intel`。

凭据只在仓库Actions Secrets配置：`UNITY_LICENSE`、`UNITY_EMAIL`、`UNITY_PASSWORD`。
固定GameCI v4会从许可文件提取序列号，再在容器中激活；本机Hub登录不等于云端已激活。
不要在聊天中发送密码，不关闭2FA。如果此账户的许可不能用于该激活方式，保留失败日志后暂停云端环节，不买Pro或重复重跑。

2026-11-04 已通过GitHub CLI将本机ULF从标准输入加密上传，邮箱/密码由用户在CLI隐藏输入中配置，三项Secrets非空检查通过。
预检成功记录：<https://github.com/XZX317568/probably-stolen-ios/actions/runs/41724888383>。
首次正式构建：<https://github.com/XZX317568/probably-stolen-ios/actions/runs/41725073375>，状态与失败处理以HANDOFF最新记录为准，不重复触发同样失败。

首次构建镜像解压报`no space left on device`，没有进入Unity激活或工程编译。当前workflow先在临时Ubuntu runner清理不用的预装SDK，要求拉取前35GiB可用空间，再独立拉取固定镜像并记录展开大小及剩余空间；不在用户本机执行这些清理。
修复后的构建：<https://github.com/XZX317568/probably-stolen-ios/actions/runs/41726629619>，镜像完整拉取、Unity激活、iOS导入/校验及内容构建已成功，但导出后处理拒绝含字母的原包版本。现已为BuildIOS增加独立数字包版本作用域和提前校验；新的候选构建还需验证完整导出与Xcode。该旧run不包含后续对话选项修复。

`BuildIOS`包含项目校验、编辑器内输入状态机检查和Addressables内容构建。导出tar保留执行权限。
Mac从固定build settings确认目标app，不递归取第一个app；使用系统codesign逐个验证ad-hoc签名，不需要开发者账号。
IPA只有Payload内的目标app，无provisioning profile。ad-hoc不是Apple开发者签名，也不等于已在目标iPad安装成功。
IPA/Xcode中间产物保留1天，诊断3天；及时下载需要保留的包，避免长期占用免费存储。

本地打包门禁测试：`python tools/ci/test_ios_artifact.py`。
没有正式build成功记录时只能记“workflow已实现，出包未验证”；预检成功不是IPA成功。

## 安装与完成条件

目标已由用户提供：iPad Air 5、iPadOS 27、LiveContainer＋SideStore。优先按 [安装说明](IPAD-INSTALL.md) 导入现有工坊 IPA，由 LiveContainer 处理签名；游戏为 IL2CPP，无游戏 JIT 需求。
如出现容器兼容错误且 SideStore 有可用名额，可用同包直接侧载作区分。此前仅允许 TrollStore / AppSync 的安装范围已被用户提供的新路线取代。
不为此项目安装越狱、升级/降级系统或购买开发者账号。无法兼容的工坊内容按用户要求跳过。

“无 Apple 开发者签名”不是通用可安装保证。IPA 须按目标安装环境处理，
检查 Payload、单个目标 app、ARM64 可执行文件、UnityFramework、数据、最低版本与签名结果。
安装错误必须按实际日志定位，不用“重装 AppSync”“降低最低系统版本”作为通用处理。

最终验收必须包括：触屏完成一个营业日、中英文、物品移动/旋转/翻转/分堆、交易、刮刮卡、
保存后杀进程重启、离线启动、后台恢复、横屏旋转、连续 20 分钟游玩。
没有对应设备证据就保留“真机待验收”。

## 触屏预览与生产输入回归

普通 Windows 启动保留原鼠标/键盘；只有 iOS 自动启用触屏。
Windows 自测包加 `-port-touch-preview` 才将鼠标左键当成一根手指：轻点、拖动、停住约0.4秒长按。
Editor 不因自身平台自动劫持鼠标。双指与工具按钮的多触点需要下述自动测试或真实设备。

```powershell
& ./tools/Test-OfflinePlayer.ps1 -TouchInput -EvidenceDirectory '<新的绝对证据目录>'
```

该模式把原始触点送入实际Player里的 `TouchInputBridge.Update`，经过统一快照、41个显式别名消费者、
`InputActionManager` 和适配的 `StandaloneInputModule`。菜单按钮由UGUI射线及Down/Up触发，
不是直接调用 `onClick`。测试包括新游戏各页、物品拖动/旋转/取消/正常放下、长按、按钮触点独占及修饰键清理；
具体已执行项以该目录的 `touch-production.json` 和 `runtime.json` 为准。
这是生产输入链测试，不是iPad硬件触屏/软键盘/Metal证明。

状态机测试（固定Unity）：

```text
-batchmode -quit -nographics -projectPath <工程>
-executeMethod IOSInputSmoke.Run -logFile <新日志>
```

结果：`Logs/input-smoke.json`；覆盖Down/Up分帧、8逻辑点阈值、长按互斥、快速划动、连续轻点、双指与取消。
正式ValidateProject同时检查游戏消费者别名，报告 `Logs/input-consumers.json`。
不要只运行状态机测试就把实际界面、存档、交易或工具条功能标为通过。

工具条复用游戏UGUI按钮样式。返回/继续/操作常驻，拖拽期间显示旋转、翻转和复位；只有原规则允许移出多个单位时，才显示数量及倍率。
快捷转移先选择目标，再轻点物品；在抬起帧之后释放绑定修饰键。
双指目标在手势开始时锁定：列表/库存滚动，原可移动面板平移，原可缩放面板使用既有保存的缩放档位。
持有物品时加入第二根游戏手指取消拖拽，不把捏合送入分堆/旋转滚轮路径。
工具条手指不计入游戏双指手势，按下后移出按钮也不会穿透。

需要按住确认的原场景控件（例如顾客在场时的门铃）保留原按住规则，不转换成长按右键。
工具条“下一位顾客”也应按住至原进度环完成再松手；移出按钮或切后台取消，不自动确认。
当前Windows Player已覆盖该控件的短按/保持/取消/释放、设置窗口双指滚动和返回，以及完整触点营业日与冷重启；iPad真机仍待验收。

完整营业日的原始触点回归：

```powershell
& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -EvidenceDirectory '<新的绝对证据目录>'
```

第一进程从新游戏走到第二天自动保存，第二个冷进程通过实际加载界面触点读取并比较11库存与关键进度。
复用已经生成的touch-day存档可加`-ResumeLoad`；继续检查平板标题栏双指缩放/平移可加`-TouchPanels`。
`-TouchBusinessDay`与原`-BusinessDay`分别保存期望数据，后者仍是原生产回调回归，不能混称触屏验证。
文字编辑时，工具条“返回/继续”变为“取消输入/完成输入”。取消使用原输入框的Escape恢复规则，完成发送一次提交并结束编辑；两者不同时触发游戏热键。正在编辑时，设置等动作仍受原热键抑制规则约束。

```powershell
& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -TouchText -EvidenceDirectory '<新的绝对证据目录>'
```

此项通过触点打开真实存档重命名，向TMP输入框投递中英文键盘字符事件，再由工具条取消/完成，最后恢复测试存档原名并加载核对进度。它不会验证iPad原生软键盘或中文输入法组合；这两项留在真机验收。
原库存控件双指滚动回归：将上面的`-TouchText`改为`-TouchGrid`。它在核对存档后，打开游戏原物品选择窗口并使用未保存的100个独立物品fixture，检查正反滚动、无误点击/拖动、物品编码不变及返回取消。该测试不改变背包规则，也不保存fixture。

触屏提示回归：

```powershell
& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -ControlHints -EvidenceDirectory '<新的绝对证据目录>'
& ./tools/Test-OfflinePlayer.ps1 -BusinessDay -ResumeLoad -ControlHints -EvidenceDirectory '<另一个新的绝对证据目录>'
```

触屏模式的原操作提示层显示六行手势指南，教程不再要求Ctrl/鼠标/空格键；工具条返回可关闭它。普通模式仍使用原键鼠提示，语言表和剧情数据不变。测试覆盖真实教程组件、中英文切换、同帧日历文字/字体以及1440×1080和1728×1080提示布局；它不替代双击、框选或硬件触屏操作验收。

### 对话选择与触屏点击区

```powershell
& ./tools/Test-OfflinePlayer.ps1 -TouchBusinessDay -ResumeLoad -TouchChoices -EvidenceDirectory '<新的绝对证据目录>'
```

先核对既有营业日档，再进入未保存的原鉴定师晋级分支，检查资金不足的禁用项、“继续”不代替选择、真实触点点击“暂时拒绝”执行原day+7回调。中英×1440/1728检查原按钮文字、至少44逻辑点点击区、选项间距、safe area及tooltip不遮挡，截图和报告一起验收。原字体角色不变；英文界面残留的中文历史/描述由现有中文字体fallback显示，不清空原文。
当前有效证据为`docs/evidence/touch-choices-r6`；电话对话分支和高dpi另待实测，不能由该鉴定师fixture代替。
