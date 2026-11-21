# 在 iPad Air 5 上试运行

目标设备：用户提供的 **iPad Air 5 / iPadOS 27 / LiveContainer + SideStore**。系统版本按用户提供值记录，尚未读取设备确认。

## 使用哪个包

本轮更新为 **100-Rev16 / 0.46.0 build12**。海森堡署名、首次独立移植说明和确认记录保留；已经确认过说明的原容器应继续保留该设置。说明含免费学习交流用途、支持正版、侵删和 `l3123109756@gmail.com`，原制作人员名单保持原样。

- 本机交付目录：`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-rev16-1/`，文件名 `ProbablyStolen-Rev16-build12-unsigned.ipa`，已下载并核验。
- IPA 大小 **250,659,636 字节**，与云端报告一致；产品源码 `504263f7472ed50c7f61d34ae95d3013a3bd7c53`，标记 `20261121-rev16-1`。本批没有公开发布安装包。
- 七项模组可分别开关：物品详情、智能排列、对话框下移、议价面板移动到左侧、声望增加显示、物品名称常显、交易显示增强。开关自动保存，关闭后恢复对应原版表现；部分模组另有设置入口。
- 原始压缩包其余 179 个模组 ID 尚未接入。完整更新说明见 [REV16-UPDATE.md](REV16-UPDATE.md)。
- 旧 build6、build8 和 build11 安装包仍保留在同级 `workshop-0.46.0-6/`、`heisenberg-0.46.0-8/`、`modfix-0.46.0-11/` 目录；旧版存档备份和旧 IPA 配合用于恢复。

## 导入与启动

1. 沿用已经能启动旧版游戏的 LiveContainer＋SideStore 配置。把本次 IPA 传到 iPad 的“文件”中；已有存档时，先完成下节的备份和替换步骤。
2. 确认 LiveContainer 的 **Test JIT-Less Mode / 测试无 JIT 模式** 通过。游戏使用 IL2CPP，不需要为游戏打开 JIT；LiveContainer 仍需其已有 SideStore 签名配置有效。
3. 在 LiveContainer 中点右上角 **＋**，选择上述 IPA，等待导入和签名完成，再点游戏卡片启动。第一次使用普通启动，不启用多窗口。
4. 横屏进入菜单，首次显示移植说明，点“我知道了，进入游戏”。随后选择简体中文，新建游戏或继续原存档；退出重开应不再自动弹出说明。若画面方向或比例不对，长按游戏卡片 → Settings / 设置 → Orientation / 方向 → Landscape / 横屏后再试。
5. 在主菜单的创意工坊／模组页面，打开需要的模组、关闭不用的模组。先继续原存档，检查日期、资金和背包，再保存、退出游戏并重新打开；同时检查模组选择是否保留。

`unsigned` 表示没有 Apple 开发者签名。导入后由 LiveContainer 的签名流程处理；不需要把原 IPA 改名或重新编译。

## 已有存档时更新

先在游戏里保存并退出。长按游戏卡片 → 设置 → 容器 → 当前容器 → 打开数据文件夹，在“文件”中把数据另存一份，再导入新 IPA。

如果 LiveContainer 提示同一游戏已存在，选择替换现有游戏，沿用原容器。官方安装代码会保留容器列表、默认数据目录和方向设置；选择“作为新 App 安装”会产生另一张卡片，可能使用另一份数据。不要先卸载旧游戏、删除容器或清理未使用的数据目录。来源：[官方安装实现](https://github.com/LiveContainer/LiveContainer/blob/main/LiveContainerSwiftUI/Views/AppList/LCAppListView.swift)、[容器设置](https://livecontainer.github.io/docs/guides/app-settings)。

更新后先确认原存档仍可读取。Rev6 到 Rev16 的存档升级已通过本机测试，真机仍需核对日期、资金与背包。备份保留到新版本游玩、保存和重启均确认正常后。

如需回退，使用旧 IPA 和**更新前的容器数据备份**。Rev16 新增了剧情字段；本轮未验证新版保存的数据能否由旧版完整读取，不能仅替换旧 IPA 就把回退视为完成。

## 如果没有成功

- **启动显示 `App returned from its main function with code 0`：** 用户已在本包遇到该错误。先点“关闭”，进入 **LiveContainer 自己的设置 → 多任务（Multitask）**，关闭 **以多任务模式自动启动（Auto Launch in Multitask Mode）**，返回列表用普通“运行”启动游戏，不选长按菜单里的“多任务”。这不是 iPad 系统的台前调度开关。官方仓库 [issue1171](https://github.com/LiveContainer/LiveContainer/issues/1171) 有同错误且关闭该选项后恢复的案例；给出该操作后，用户于2026-11-04反馈“可以玩了”；启动阻断已解除，具体开关状态未独立读取。
- 若普通启动仍报同样错误，提供 LiveContainer 版本和报错页“复制”的内容；若无新增详情，再按下述 SideStore 路线区分。无需先删除游戏或存档。
- 导入或签名失败：保留完整错误和 LiveContainer 版本，先区分签名配置问题与包格式问题。
- 导入成功但启动闪退：保留错误或崩溃日志。若 SideStore 有可用 App 名额，可用同一 IPA 直接侧载，以区分 LiveContainer 容器兼容问题与游戏自身问题；不要为腾名额删除其他 App。
- 不兼容的工坊内容按用户要求跳过；会影响存档的内容不能直接删数据。不要把首启失败直接归因于所有 Unity 游戏不兼容。

## 当前证据

**已确认：** Rev16 的 Unity 2021.3.45f2 / IL2CPP 导出、Xcode 26.6 设备版 ARM64 编译、ad-hoc 严格签名检查和 IPA 打包成功。本机下载后通过 ZIP/CRC、版本、iPad、左右横屏、两个 ARM64 程序、13 个本地 Addressables bundle 和无 provisioning profile 检查；IL2CPP 元数据包含 Rev16、构建标记、七项模组、海森堡署名和首次说明确认键。旧 Rev6 存档升级、Rev16 触屏营业日保存与冷进程重读已通过 Windows 测试。七项模组完整功能检查通过，关闭选择及设置在冷启动后保留；证据分别在 `rev16-workshop-r8b/workshop/` 与 `rev16-workshop-r8c/workshop-restart/`。

测试中曾出现间歇性的工坊入口注入触点计数失败；保留了失败记录，增加诊断后原中心点复验通过，具体原因尚未确认。此项桌面自动化结果不替代 iPad 硬件触屏检查。

**已确认（历史真机反馈）：** 2026-11-04 用户在收到关闭 LiveContainer 自动多任务、使用普通启动的操作后回复“可以玩了”。当时 build6 在其 iPad Air 5 上已能启动并游玩，原 `main function with code 0` 启动阻断已解除。期间未改动或重建 IPA。

**已确认（用户存档反馈）：** 用户对保存退出重进及日期、资金、背包核对回复“都正常”。

**未执行：** build12 在 iPad 上的安装、原存档重启、模组开关、硬件触屏、Metal 效果、软键盘、后台恢复及连续游玩检查。旧 build6 的用户反馈仅对应当时版本。SideStore 直接侧载未执行。

官方依据：[导入方式](https://github.com/LiveContainer/LiveContainer#installing-apps)、[版本与崩溃说明](https://livecontainer.github.io/docs/faq/app-crashes)、[无 JIT 模式](https://livecontainer.github.io/docs/faq/jit-less-mode-setup)、[方向设置](https://livecontainer.github.io/docs/guides/app-settings)。
