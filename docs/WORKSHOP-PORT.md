# 离线工坊内容：选品与移植状态

> 2026-11-04 用户最新范围：装不了的内容跳过。当前交付候选保留已接入的《物品详情》和《智能排列》及其独立开关，其余八项未取得真实内容，本轮不再作为交付阻断项。以下十项榜单作为历史选品依据保留，不代表都已移植。安装目标更新为 iPad Air 5 / 用户提供的 iPadOS 27 / LiveContainer＋SideStore，见 `IPAD-INSTALL.md`。

## 首批选这十项，不使用联网或运行时 DLL 注入

2026-11-03 23:00 UTC 取得官方 90 日热门和全时期好评榜各前 30 项，合并 36 项。原始 HTML、公开条目详情和逐项评分保存在 `evidence/workshop-inventory-r1/`；`verified-rankings.json` 从官方页面内 `valve-ssr-data` 的准确 `workshop_browse` 查询提取，已与采集清单的全部 ID 和顺序核对。

首批选择兼顾常用信息、整理操作及新增玩法，避免只有几个容易实现的显示开关。联机模组不进入离线版；功能重叠项需要在设置中解释并测试组合。

| 条目 | 工坊 ID | 好评榜 | 90 日热门 | 星级 / 评价数 | 当前订阅 |
|---|---|---:|---:|---:|---:|
| 鉴定助手 | 3828921912 | 1 | 15 | 5 / 773 | 144,266 |
| 物品详情 | 3828868413 | 3 | 12 | 5 / 625 | 125,172 |
| 智能仓库排列 | 3829206666 | 4 | 1 | 5 / 439 | 133,499 |
| 客户需求高亮 | 3828938065 | 5 | 4 | 5 / 431 | 142,401 |
| 卷帘门事件 | 3829019153 | 10 | 11 | 5 / 336 | 112,058 |
| 声望增加显示 | 3829053332 | 13 | 2 | 5 / 282 | 99,133 |
| Pen 的自学习强化机 | 3828925546 | 2 | 10 | 5 / 648 | 40,353 |
| 酿酒拓展 | 3829730904 | 8 | 13 | 5 / 390 | 35,132 |
| Pen 的便捷改进 | 3829957165 | 11 | 5 | 5 / 322 | 17,296 |
| Pen 的移液器 | 3829409725 | 7 | 6 | 5 / 407 | 23,765 |

订阅及评价是本次页面快照，不是固定值。星级为 Steam 给出的汇总星级，评价数不是“好评人数”。条目地址统一为 `https://steamcommunity.com/sharedfiles/filedetails/?id=<工坊ID>`。

## 已取得的真实内容与剩余依赖

**已确认：** 官方榜单及详情取得成功，Actions run [41735631867](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41735631867)。它只采集公开资料，没有下载或安装模组。

《物品详情》的工坊说明直接提供作者仓库 [Nwflower/item-details](https://github.com/Nwflower/item-details)。固定提交 `ec5ec68dbbb006e9135cf05e1db9fc1c0184e4a7`、版本 0.7.5 的完整作者快照已纳入 `ThirdPartySources/ItemDetails/`，来源记录在该目录的 `PORT-SOURCE.json`。源码、AGPL-3.0 许可、原测试及 11 语言文本完整存在，已有简体中文无需重译。原始快照不在 Unity 导入路径；改写后的 75 份源码在 `Assets/iOSPort/ItemDetails/Generated`，通过 29 个明确生产方法/重载静态接入，没有运行时 Harmony。真实 Unity 编译和 Windows 构建已通过，菜单主开关、中英文 23 项完整配置窗口和应用/保存已实际触点运行；整体功能回归仍在进行，尚未纳入新 IPA。初始克隆保留于 `D:/Documents/深空当铺/work/workshop-sources/item-details` 作只读参考。

该版本包括真伪与价值拆解、液体/机器/模组信息、顾客提醒与对话回看、双击检视/扫描、右键扫描及独立功能设置。不能只移植其中一个提示函数就把整个模组标为完成。源码使用 C# 10 语法和 Harmony；iOS 需要静态编译并把补丁改接真实生产入口，保留原算法、配置含义及语言文本，不在运行时载入 DLL 或热补丁。

另已取得作者公开的 [Nwflower/smart-inventory-arrange](https://github.com/Nwflower/smart-inventory-arrange) 固定提交 `35b69fde4670feb6c9c04de1de2dd3a9e37fc34f`，manifest 版本 **1.0.1**，完整快照在 `ThirdPartySources/SmartInventoryArrange/`。这是作者公开源码版，不等同于已下载当前 Steam 工坊包。Git 传输重置后，经 GitHub 官方固定提交 archive API 成功取得；未执行或导入。源码采用 **FSL-1.1-MIT**、算法上游 MIT，完整许可随快照保留；当前个人内部使用路线不改变，不将其宣称为无限制开源许可。《智能排列》已完成静态接入：原生五行排序菜单扩展两行（智能排列／不动固定物品），后台纯托管求解、提交前快照复核与失败回滚沿用作者实现，无 Harmony 与运行时 DLL；Windows 生产入口回归见 `evidence/workshop-smart-r7`。

其余八项尚未取得代码或内容。公开 `GetPublishedFileDetails` 返回的 `file_url`/`filename` 为空，不能拼接或猜测下载 URL。Valve 官方 SteamCMD 首次匿名登录在用户资料阶段超时；定点改为 TCP 后匿名登录成功，但鉴定助手条目的实际下载返回 `Failure`，没有文件，日志未说明具体原因。证据为 `evidence/workshop-content-r1/`、`workshop-content-r2/`。后续使用作者公开发行包/源码，或由用户经官方 Steam 登录取得订阅内容，不在聊天或脚本提供密码。源文件可用前，不制造空开关，也不将自主仿制功能冒充原模组。

## 每项完成必须有的证据

1. 记录来源、版本、作者及许可，取得对应真实源码/资源。
2. 静态编译，在 iOS 离线策略下不启动 Steam、Harmony、外部 DLL 或网络。
3. 主开关及原有子选项可用，简体中文完整；英文独有文本翻译后核对参数、单位和富文本。
4. 通过实际生产入口操作，开关前后能观察到对应行为，关闭后恢复原版。
5. 冷启动后保留选择；有新增物品/进度的内容，先实现停用时的安全提示及存档保留策略，不删除数据来“恢复原版”。
6. 中英文界面、触屏入口、组合冲突和实际 IL2CPP 构建通过，再纳入包含工坊内容的 IPA。

当前《物品详情》已通过 **Windows 两次冷进程的菜单/配置/双语 tooltip/估价/鉴定预填/主子开关持久化回归**（`evidence/workshop-runtime-r6`）；原营业日档的11物品核对未变。双击与长按扫描完整输入、机器/水/顾客等功能及 IL2CPP 运行表现仍待验收。《智能排列》已通过 **原生菜单两行、真实触点求解、固定物品保留、停用恢复五行、求解中取消不提交、两进程重启持久化**（`evidence/workshop-smart-r7`），IL2CPP/Metal 运行表现与真机仍待验收；其余八项为**内容未取得**。

两项内容已随工坊版候选包进入 IPA：`build-delivery/workshop-0.46.0-6/ProbablyStolen-workshop-unsigned.ipa`（0.46.0/build6，源码 `caf4f70`，run 41762783713）。包内 `resources.assets` 已核对含智能排列 `directional21` 与《物品详情》中文语言表，Addressables 13 个 iOS bundle 与 catalog 齐全；设备安装与运行尚无证据。基础版 `base-0.46.0-4` 不含这些内容。
