# 在 iPad Air 5 上试运行

目标设备：用户提供的 **iPad Air 5 / iPadOS 27 / LiveContainer + SideStore**。系统版本按用户提供值记录，尚未读取设备确认。

## 使用哪个包

使用 **0.46.0 / build 8 海森堡署名版**，首次进入主菜单时显示独立移植说明，点“我知道了，进入游戏”后不再自动出现。说明含免费学习交流用途、支持正版、侵删和`l3123109756@gmail.com`，原制作人员名单保持原样。继续内含《物品详情》和《智能排列》，两项均有独立开关。其余八项未取得真实内容，本轮跳过。

- 本机：`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-8/ProbablyStolen-unsigned.ipa`，已下载核验。
- iPad 下载：[build8 私有 Actions 安装包](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41998620852/artifacts/13405746422)。需要在 Safari 登录有仓库权限的 GitHub 账号；下载的是 ZIP，先在“文件”中解压，再选择里面的 IPA。Artifact 有保留期限；过期后使用本机副本，不必重跑构建。
- IPA为 **249,589,359 字节**，与云端报告一致，源码`9e5a299`。新包真机待确认。
- 旧build6已由用户确认游玩、存档重启正常，保留于`D:/Documents/深空当铺/build-delivery/workshop-0.46.0-6/ProbablyStolen-workshop-unsigned.ipa`；旧包不含海森堡署名与新弹窗。

## 导入与启动

1. 查看 LiveContainer 版本。官方针对 iOS 26.4 及以上要求 **3.6.65 或更新版本**；2026-11-04 查询官方最新稳定版为 3.8.0。这不是本游戏已在 iPadOS 27 运行通过的证明。
2. 确认 LiveContainer 的 **Test JIT-Less Mode / 测试无 JIT 模式** 通过。游戏使用 IL2CPP，不需要为游戏打开 JIT；LiveContainer 仍需其已有 SideStore 签名配置有效。
3. 在 LiveContainer 中点右上角 **＋**，选择上述 IPA，等待导入和签名完成，再点游戏卡片启动。第一次使用普通启动，不启用多窗口。
4. 横屏进入菜单，首次显示移植说明，点“我知道了，进入游戏”。随后选择简体中文，新建游戏或继续原存档；退出重开应不再自动弹出说明。若画面方向或比例不对，长按游戏卡片 → Settings / 设置 → Orientation / 方向 → Landscape / 横屏后再试。
5. 在游戏的离线工坊菜单中，可分别开关《物品详情》《智能排列》。先完成新游戏、接客、物品移动、保存，再退出游戏重新打开并继续存档。

`unsigned` 表示没有 Apple 开发者签名。导入后由 LiveContainer 的签名流程处理；不需要把原 IPA 改名或重新编译。

## 已有存档时更新

先在游戏里保存并退出。长按游戏卡片 → 设置 → 容器 → 当前容器 → 打开数据文件夹，在“文件”中把数据另存一份，再导入新 IPA。

如果 LiveContainer 提示同一游戏已存在，选择替换现有游戏，沿用原容器。官方安装代码会保留容器列表、默认数据目录和方向设置；选择“作为新 App 安装”会产生另一张卡片，可能使用另一份数据。不要先卸载旧游戏、删除容器或清理未使用的数据目录。来源：[官方安装实现](https://github.com/LiveContainer/LiveContainer/blob/main/LiveContainerSwiftUI/Views/AppList/LCAppListView.swift)、[容器设置](https://livecontainer.github.io/docs/guides/app-settings)。

更新后先确认原存档仍可读取。本机保留 build6 IPA，可在同一容器替换回旧版；备份保留到新版本游玩和保存重启确认正常后。

## 如果没有成功

- **启动显示 `App returned from its main function with code 0`：** 用户已在本包遇到该错误。先点“关闭”，进入 **LiveContainer 自己的设置 → 多任务（Multitask）**，关闭 **以多任务模式自动启动（Auto Launch in Multitask Mode）**，返回列表用普通“运行”启动游戏，不选长按菜单里的“多任务”。这不是 iPad 系统的台前调度开关。官方仓库 [issue1171](https://github.com/LiveContainer/LiveContainer/issues/1171) 有同错误且关闭该选项后恢复的案例；给出该操作后，用户于2026-11-04反馈“可以玩了”；启动阻断已解除，具体开关状态未独立读取。
- 若普通启动仍报同样错误，提供 LiveContainer 版本和报错页“复制”的内容；若无新增详情，再按下述 SideStore 路线区分。无需先删除游戏或存档。
- 导入或签名失败：保留完整错误和 LiveContainer 版本，先区分签名配置问题与包格式问题。
- 导入成功但启动闪退：保留错误或崩溃日志。若 SideStore 有可用 App 名额，可用同一 IPA 直接侧载，以区分 LiveContainer 容器兼容问题与游戏自身问题；不要为腾名额删除其他 App。
- 不兼容的工坊内容按用户要求跳过；会影响存档的内容不能直接删数据。不要把首启失败直接归因于所有 Unity 游戏不兼容。

## 当前证据

**已确认：** build8云端IL2CPP / ARM64 / Xcode16.2构建、签名检查及打包成功；下载后检查ZIP/CRC、iPad、左右横屏、两个ARM64程序、13个本地Addressables bundle、无provisioning profile均通过；元数据包含新说明标题、邮箱及确认键。Windows首启中英文4:3画面、真实触点确认、新游戏与冷重启不重复弹窗均已通过。证据在`docs/evidence/ci-build-r5/`与`docs/evidence/portnotice5/`。

**已确认（用户真机反馈）：** 2026-11-04 用户在收到关闭 LiveContainer 自动多任务、使用普通启动的操作后回复“可以玩了”。当前 build6 在其 iPad Air 5 上已能启动并游玩，原 `main function with code 0` 启动阻断已解除。期间未改动或重建 IPA。

**已确认（用户存档反馈）：** 用户对保存退出重进及日期、资金、背包核对回复“都正常”。

**未执行：** build8的iPad安装、首次弹窗确认与原存档重启；完整营业日与全部触屏动作、Metal效果检查、软键盘、后台恢复及连续20分钟专项，尚待逐项结果。SideStore直接侧载未执行，现有路线已可启动，无需为排查再切换安装方式。

官方依据：[导入方式](https://github.com/LiveContainer/LiveContainer#installing-apps)、[版本与崩溃说明](https://livecontainer.github.io/docs/faq/app-crashes)、[无 JIT 模式](https://livecontainer.github.io/docs/faq/jit-less-mode-setup)、[方向设置](https://livecontainer.github.io/docs/guides/app-settings)。
