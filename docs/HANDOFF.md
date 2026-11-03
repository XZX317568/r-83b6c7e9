# iPad 移植交接记录

## 当前进度（2026-11-03）

本文件记录实际执行状态。用户已批准 P0–P6 移植计划；当前已落实 P0 基线和 P1 首批迁移，等待 Unity 正常激活后继续真实导入。
固定 Unity 2021.3.45f2 (88f88f591b2e)，不升级，不重写游戏。

- 工作工程：`D:\Documents\深空当铺\ios-port`
- 只读基线：`D:\Documents\深空当铺\work\rip-project\ExportedProject`
- 原始压缩包和原 Windows 游戏保持不动。
- 已有 AquacultureHelper、MachineWineRack、StoreClientListStory 修复保留。
- 已有 24 个后处理 Shader、12 个 ComputeShader 恢复保留。
- 初始离线编译通过不代表 Unity 导入、Editor 或 iOS 编译通过。

## 阶段状态

| 阶段 | 状态 | 通过所需证据 |
| --- | --- | --- |
| P0 可恢复基线 | 基线完成；外部条件未齐 | 许可恢复，镜像可取得，仓库/额度确认 |
| P1 Unity 工程恢复 | 首批迁移已验证；阶段未通过 | 实际 Unity 导入/编译、无 Missing Script |
| P2 资源恢复 | TMP 源码已恢复；阶段未通过 | 14 组本地化、字体与效果实际可用 |
| P3 平台与存档 | 未执行 | 平台隔离和保存/重启回归 |
| P4 触控 | 未执行 | 生产入口手势测试及触屏核心流程 |
| P5 CI / IPA | 未执行 | Actions 成功运行链接、IPA 检查 |
| P6 iPad 验收 | 未执行 | 目标设备与核心循环、存档和 20 分钟测试 |

## 外部条件（相互独立）

| 条件 | 状态 | 恢复条件 / 负责人 |
| --- | --- | --- |
| 本地 Unity 许可 | 未通过：No valid Unity Editor license found | 用户通过 Unity Hub 正常登录激活 |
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
