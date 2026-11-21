# Rev16 iPad 更新

本次使用项目目录中的 `Probably Stolen-v100-REV16.zip` 更新游戏代码和资源，游戏版本从 `100-Rev6` 升为 `100-Rev16`。iOS 包版本为 `0.46.0/build12`，内部标记为 `20261121-rev16-1`。

IPA 已生成并下载核验：`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-rev16-1/ProbablyStolen-Rev16-build12-unsigned.ipa`，**250,659,636 字节**。产品源码为 `504263f7472ed50c7f61d34ae95d3013a3bd7c53`。

本批已获用户授权编译并使用 Devin macOS 云端，云端模型保持 Free。源代码和构建材料仅走现有私有仓库、指定云端会话及本地交付目录。

## 工坊中可独立开关的七项内容

在主菜单打开创意工坊／模组页面，勾选需要的内容即可使用。开关即时生效、自动保存，退出重开保留选择。物品详情、智能排列和物品名称常显提供各自的功能设置入口。

| 模组 | 本批处理 | 效果 |
| --- | --- | --- |
| 物品详情 | 保留并适配 Rev16 | 真伪、价值、机器、液体、鉴定和扫描信息 |
| 智能排列 | 保留并适配 Rev16 | 长按容器空格打开整理菜单，支持保留固定物品 |
| 对话框下移 | 新增 | 下移顾客和治安官气泡，关闭后恢复位置 |
| 议价面板移动到左侧 | 新增 | 调整议价布局，关闭后恢复位置 |
| 声望增加显示 | 新增 | 成交后显示声望变化 |
| 物品名称常显 | 新增 | 常显标签打印机设置的自定义名称；可触屏调整样式 |
| 交易显示增强 | 新增 | 交易利润、易物合计及议价信息 |

新增五项取自用户提供压缩包的对应 `Mods/` 目录，原作者和版本记录在各自 `Assets/iOSPort/BundledMods/*/StaticPort.cs` 中。使用静态编译的实际模组实现及明确游戏调用点，iOS 不加载外部 DLL。物品详情和智能排列继续使用 `ThirdPartySources/` 内的固定作者快照和随附许可。

压缩包去重后有 **186 个模组 ID**，本包接入上表 **7 项**。其余 **179 项尚未移植**，没有放置不可用的开关。完整盘点位于本机 `work/update-v100/mod-inventory.md` 与 `work/update-v100/mods-audit/`。

## 更新与存档

继续使用存档标识 `Questing Goose Studio / Probably Stolen`，保留海森堡署名及首次说明的确认键 `portNoticeAcceptedVersion`。更新方式见 [iPad 安装说明](IPAD-INSTALL.md)；保留原 LiveContainer 容器和更新前存档备份。

旧 Rev6 营业日存档在 Rev16 下已成功读取。检查覆盖原有字段；30 个新增剧情字段按 Rev16 默认值补齐。Rev16 新营业日的触屏操作、保存和冷进程重读也已通过。

## 验证状态

- Windows r6 构建成功，Unity 固定为 `2021.3.45f2`，Burst 固定为 `1.6.6`。
- `docs/evidence/rev16-touchday-r1/`：完整触屏营业日与保存重启通过。
- `docs/evidence/rev16-workshop-r3/`：五个新增模组的触屏开关、实际效果、关闭恢复，以及名称设置中文和触屏滚动通过。
- `docs/evidence/rev16-workshop-r8b/workshop/`：完整七项模组生产路径通过，进程返回 0、`workshop-production-verified`、`errors=[]`。覆盖智能排列实际排序、固定物品、关闭恢复和取消；物品详情扫描菜单适配 Rev16 新增“配置”行，原生 1×8 扩为 1×9，扫描开关和触屏扫描通过。
- `docs/evidence/rev16-workshop-r8c/workshop-restart/`：冷进程重读、七项模组选择与设置持久化、实际功能复验通过。r7、r8b 冷启动曾出现 ButtonMod 注入触点计数 0；增加点击前后诊断后，仍用按钮原中心点和真实输入链通过，未绕过断言。具体间歇原因尚未确认；点击后命中的 PanelTitle 不能证明按下前遮挡。诊断只编入 `PORT_OFFLINE_DESKTOP`，本批 IPA 产品源码未改。
- 本机 iOS 首次导出在 IL2CPP 文件复制阶段遇到中文路径触发的短文件名冲突；使用指向同一工程的英文目录联接 `D:/Documents/ps-ios-rev16` 后，第二次导出成功。输出为 IL2CPP、iPad、`0.46.0/build12`，13 个本地 Addressables bundle 完整。证据：`docs/evidence/rev16-ios-build/`。
- 指定 Devin Mac Free 会话使用 Xcode 26.6 / iOS SDK 26.5，`Release/iphoneos/arm64` 编译一次通过，未应用兼容补丁；启动画面预检无错误和警告。ad-hoc `codesign --verify --deep --strict` 通过。原始构建日志与配置保存在 `docs/evidence/rev16-ipa/build-evidence.zip`。
- 本机 IPA 校验通过：ZIP CRC、78 个条目、顶层仅 Payload、单 iPad app、最低 iOS 12.0、左右横屏、两个 ARM64 程序、13 个本地 Addressables bundle、无 provisioning profile。IL2CPP 元数据包含 Rev16、构建标记、七项模组、海森堡署名、邮箱及 `portNoticeAcceptedVersion`。报告见 `docs/evidence/rev16-ipa/ipa-check.json`。
- 本批 iPad 真机安装、Metal 渲染和硬件触屏体验尚未验证。
