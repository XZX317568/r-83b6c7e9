# 在 iPad Air 5 上试运行

目标设备：用户提供的 **iPad Air 5 / iPadOS 27 / LiveContainer + SideStore**。系统版本按用户提供值记录，尚未读取设备确认。

## 使用哪个包

使用 **0.46.0 / build 6 工坊版**，内含《物品详情》和《智能排列》，两项均有独立开关。其余八项未取得真实内容，本轮跳过，不阻塞基础游戏安装。

- 本机：`D:/Documents/深空当铺/build-delivery/workshop-0.46.0-6/ProbablyStolen-workshop-unsigned.ipa`
- iPad 下载：[私有 Actions 安装包 artifact](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41762783713/artifacts/13293526356)。需要在 Safari 登录有仓库权限的 GitHub 账号；下载的是 ZIP，先在“文件”中解压，再选择里面的 IPA。Artifact 有保留期限；过期后使用本机副本，不必重跑构建。
- 当前文件为 **249,581,558 字节**，与随包 `ipa-validation.json` 一致。旧人工报告的 249,582,506 字节为记录错误。

## 导入与启动

1. 查看 LiveContainer 版本。官方针对 iOS 26.4 及以上要求 **3.6.65 或更新版本**；2026-11-04 查询官方最新稳定版为 3.8.0。这不是本游戏已在 iPadOS 27 运行通过的证明。
2. 确认 LiveContainer 的 **Test JIT-Less Mode / 测试无 JIT 模式** 通过。游戏使用 IL2CPP，不需要为游戏打开 JIT；LiveContainer 仍需其已有 SideStore 签名配置有效。
3. 在 LiveContainer 中点右上角 **＋**，选择上述 IPA，等待导入和签名完成，再点游戏卡片启动。第一次使用普通启动，不启用多窗口。
4. 横屏进入菜单，选择简体中文，新建游戏。若画面方向或比例不对，长按游戏卡片 → Settings / 设置 → Orientation / 方向 → Landscape / 横屏后再试。
5. 在游戏的离线工坊菜单中，可分别开关《物品详情》《智能排列》。先完成新游戏、接客、物品移动、保存，再退出游戏重新打开并继续存档。

`unsigned` 表示没有 Apple 开发者签名。导入后由 LiveContainer 的签名流程处理；不需要把原 IPA 改名或重新编译。

## 如果没有成功

- 导入或签名失败：保留完整错误和 LiveContainer 版本，先区分签名配置问题与包格式问题。
- 导入成功但启动闪退：保留错误或崩溃日志。若 SideStore 有可用 App 名额，可用同一 IPA 直接侧载，以区分 LiveContainer 容器兼容问题与游戏自身问题；不要为腾名额删除其他 App。
- 不兼容的工坊内容按用户要求跳过；会影响存档的内容不能直接删数据。不要把首启失败直接归因于所有 Unity 游戏不兼容。

## 当前证据

**已确认：** 云端 IL2CPP / ARM64 / Xcode 构建成功；本次重新读取 IPA 确认 0.46.0/build6、iPad、左右横屏、UnityFramework、13 个本地 Addressables bundle、无 provisioning profile。Windows 核心流程与存档已有验证记录。

**未执行：** 本包通过 LiveContainer 或 SideStore 在该 iPad 安装、启动、触屏、Metal、软键盘、保存冷重启、后台恢复及连续20分钟运行。当前设备工具未发现可连接设备，无法代替用户在 iPad 点选导入。

官方依据：[导入方式](https://github.com/LiveContainer/LiveContainer#installing-apps)、[版本与崩溃说明](https://livecontainer.github.io/docs/faq/app-crashes)、[无 JIT 模式](https://livecontainer.github.io/docs/faq/jit-less-mode-setup)、[方向设置](https://livecontainer.github.io/docs/guides/app-settings)。
