# iPad 移植交接记录

## 当前进度（2026-11-03）

本文件记录实际执行状态。用户已批准 P0–P6 移植计划；当前开始 P0/P1。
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
| P0 可恢复基线 | 执行中 | 本地 Git 基线、许可检查、独立外部条件状态 |
| P1 Unity 工程恢复 | 未执行 | 官方包和脚本迁移、实际 Unity 导入/编译、无 Missing Script |
| P2 资源恢复 | 未执行 | 14 组本地化、字体与效果实际可用 |
| P3 平台与存档 | 未执行 | 平台隔离和保存/重启回归 |
| P4 触控 | 未执行 | 生产入口手势测试及触屏核心流程 |
| P5 CI / IPA | 未执行 | Actions 成功运行链接、IPA 检查 |
| P6 iPad 验收 | 未执行 | 目标设备与核心循环、存档和 20 分钟测试 |

## 外部条件（相互独立）

| 条件 | 状态 | 恢复条件 / 负责人 |
| --- | --- | --- |
| 本地 Unity 许可 | 待实际启动核实 | 如无有效许可，用户通过 Unity Hub 正常登录激活 |
| GameCI iOS 镜像 | 待核实标签 | `unityci/editor:ubuntu-2021.3.45f2-ios-3`，不得擅自换版本 |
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
