# iPhone / iPhone Duo 移植说明

## 当前交付

- 版本：`100-Rev16 / 0.46.0 build13`，`BUILD_MARK=20261122-iphone-1`。
- 包：`build-delivery/heisenberg-0.46.0-iphone-1/ProbablyStolen-iPhone-build13-unsigned.ipa`，250,693,840 字节。
- 源码提交：`661aefb`（手机移植与通用构建支持；Devin 报告里的 `504263f7` 是 Mac 仓库旧 HEAD）。
- 设备族：`UIDeviceFamily=[1,2]`，iPhone 与 iPad 通用；仅左右横屏；最低 iOS 12.0；ARM64/Metal/IL2CPP；ad-hoc 签名，无 Apple 开发者签名。
- 保留：`com.qqg.probablystolen`、0.46.0、海森堡署名、首次移植说明与 `portNoticeAcceptedVersion`、原存档身份、7 个可独立开关的静态模组。

## 小屏体验

手机默认仍是**全景店铺**，不把整个商店强行缩成一张小图。只有在需要精细操作时才进入工作区：

- 「背包」：把实时背包窗口放大到安全区，整个背包优先完整可见；双指可平移/缩放查看细节。
- 「柜台」：同时放入前柜/后柜，进入时临时把半透明柜台改为不透明，退出后恢复原来的透明度和店铺布局。
- 「交易」：真实谈判打开时自动进入阅读视图；商品行、合计和确认按钮在同一屏内，列表可滚动。工具栏「交易」只适配已经打开的谈判，不会凭空打开空交易。
- 底部工具栏保持 44pt 触控高度，并避开刘海/灵动岛/Home 指示条的安全区；「全景」随时退出工作区，「返回」优先关闭工作区。
- iPhone Duo 内屏 890×626pt 超过了旧的 600pt 阈值，现在用 `UIDevice.userInterfaceIdiom == Phone` 判断手机类设备；折叠/展开时轮询 `Screen` 与 `SafeArea`，变化后关闭工作区、还原面板并清空触摸状态。
- 工坊菜单继续使用原离线工坊的滚动列表，7 个模组开关和作者设置窗口保持不变；本次不把未移植的 179 个模组计入交付。

## 关键实现

- `PortScreen.cs`：`PixelsPerPoint`（iOS 原生视图宽度）、`SafeArea`、`PhoneIdiom`、`Compact`；`OfflinePhoneSmoke` 用 `PreviewScale`/`PreviewSafeArea`/`PreviewPhoneIdiom` 做 Windows 视口模拟。
- `PortPhoneFocus.cs`：复用实时 `PixelWindow`/`NegotiationTabletFrame`，重挂到手机工作区；关闭时按逆序恢复父级、兄弟顺序、锚点、尺寸、位置和缩放。背包/柜台使用 `PixelWindow.widthPixels/heightPixels` 作为权威尺寸；柜台网格临时设为不透明。
- `PortTouchToolbar.cs`：手机紧凑模式右下角 5 个按钮（交易/柜台/背包/全景/菜单），44pt 高；对话选择、输入和拖动物品时隐藏工作区入口。
- `PortTwoFingerRouter.cs`：工作区手势单独路由；交易不参与全局捏合，避免误触。
- `PixelWindow.cs`：新增只读 `transparencyAmount`，供手机工作区保存/恢复柜台透明度。
- `OfflinePhoneSmoke.cs`：真实触摸打开背包、柜台、交易，检查真实物品 raycast、44pt 安全区、柜台物品、交易行、展开还原；柜台夹具使用真实物品并把归属标记临时改为非玩家所有，测试后恢复。

## 已验证

- Windows smoke 四个视口：1704×786@2、1334×750@2、1356×932@2、Duo 内屏代理 1335×939@1.5；均通过紧凑布局、44pt 工具栏、安全区、背包真实物品命中、柜台、交易自动聚焦、交易行和展开还原。证据：`docs/evidence/iphone-phone-r14/phone-layout/`（截图、`phone-layout.json`、`runtime.json`）。
- 通用 iOS 导出：13 个本地 Addressables bundle，iPhone/iPad 两套 LaunchScreen；Xcode 26.6/SDK 26.5，Release/iphoneos/arm64，`BUILD SUCCEEDED`，无兼容补丁。
- IPA：ZIP/plist、`UIDeviceFamily=[1,2]`、两族横屏、ARM64 两个 Mach-O、13 bundles、无 provisioning profile、无 Windows bundle、`BUILD_MARK=20261122-iphone-1` 均在本地复核。证据：`docs/evidence/iphone-ipa/ipa-check.json` 与 `ipa-validation.json`。

## 未执行

- 真实 iPhone、iPhone Duo 和 iPad 上的 build13 安装、硬件触摸、折叠/展开、后台恢复、连续 20 分钟游玩。
- 交易夹具使用了测试存档中的真实物品和临时归属翻转；真机交易、议价和确认仍需实际操作。
- Windows smoke 不能替代 iOS Metal 渲染和真实安全区/灵动岛表现。
