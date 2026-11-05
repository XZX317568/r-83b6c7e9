# 《深空当铺》iPad 移植版公开分享说明

核对日期：2026-11-05。移植署名：海森堡。

这份说明只处理原游戏本体的公开分享：原游戏程序、美术、音乐、剧情、名称和商标，以及基于现有 Windows 版本制作 iPad 移植的授权边界。

## 结论：演示按视频政策发布，完整 IPA 需要书面再分发许可

当前建议先发布带原创讲解的游玩演示和开发记录。完整 IPA 包含原游戏程序和资源；目前没有已核实的书面许可覆盖公开分发这个移植包，也没有许可覆盖公开整套还原工程。

“免费分享”“仅供学习”“请于 24 小时内删除”“侵删”“请支持正版”都不能自行授予改编或再分发权。让下载者购买正版，也不会自动赋予发布者上传完整游戏包的权限。是否收费与是否获得再分发许可是两个问题。

Steam 官方商店列明原作开发者为 **Questing Goose Studio**，发行商为 **tinyBuild**。tinyBuild 使用条款第 7 节限制未经授权的内容分发、出版、修改和改编；第 8 节对用户生成内容的安排不能直接当作完整移植包的许可。Steam 订户协议也包含个人使用、复制和分发限制及其例外。具体授权仍应由实际权利人书面确认，适用地区法律和合同条款也需单独核对。

来源：

- [Steam 商店页面](https://store.steampowered.com/app/4348910/)
- [Steam 官方商店数据（开发者、发行商、支持邮箱）](https://store.steampowered.com/api/appdetails?appids=4348910&l=schinese)
- [tinyBuild 使用条款](https://www.tinybuild.com/tou)
- [Steam 订户协议](https://store.steampowered.com/subscriber_agreement/)

游戏专属 EULA 链接本次返回加载错误，不能据此推断“没有 EULA”。在拿到书面回复前，不应把完整 IPA 上传到公开网盘、论坛、GitHub Release 或公开仓库。

## 署名写法

发布页、演示片尾和包内说明建议使用：

> 非官方 iPad 移植与触控适配：海森堡
> 原作开发：Questing Goose Studio
> 原作发行：tinyBuild

现有源码已在主菜单版本标签下加入“iPad 移植：海森堡”，保留原制作人员名单。这个署名只说明本次移植贡献，不表示海森堡创作了原游戏，也不表示已经获得官方授权。

本批0.46.0/build8已成功完成私有Actions构建并下载核验，源码`9e5a299`。首次启动独立移植说明包含海森堡署名、免费学习用途、支持正版、侵删和邮箱；确认后不再自动出现，主菜单保留“iPad 移植：海森堡”，原制作人员名单保持原样。Windows双语4:3及冷重启验证已通过，build8真机待确认；旧build6仍是用户已确认游玩与存档正常的基线。包位置及有效证据见交接记录；以后新批次仍等用户明确要求构建。

## 免费、学习用途与支持正版说明

按用户要求补充以下文案，供游戏内说明与发布页使用：

> 非官方 iPad 移植与触控适配：海森堡。
>
> 本移植项目免费，仅作个人学习、技术研究与交流使用，不用于商业用途。
>
> 原作由 Questing Goose Studio 开发、tinyBuild 发行。游戏程序、美术、音乐、剧情等内容及相关权利归原权利人所有。
>
> 请支持正版，在 Steam 购买原作：<https://store.steampowered.com/app/4348910/>
>
> 侵删：如权利人认为本项目涉及侵权，请联系海森堡，我会及时核实并下架相关内容。
>
> 联系方式：l3123109756@gmail.com

可复制的独立文案见 [RELEASE-NOTE.zh-CN.md](RELEASE-NOTE.zh-CN.md)。这段说明表达项目用途和处理承诺，完整 IPA 的公开分发仍以取得适用授权为前提。

## 可以直接使用的演示文案

tinyBuild 的[视频政策](https://www.tinybuild.com/influencer-policy)允许在实况、直播和类似视频中使用游戏画面和声音，但要求使用适用的视频平台并加入自己的原创内容；纯原声搬运或转载官方视频不属于该许可。该政策允许视频广告或平台变现，但没有授予完整游戏包或移植 IPA 的再分发权。

标题：

> 《深空当铺》非官方 iPad 移植进度｜海森堡

正文：

> 我是海森堡，这是我制作的《深空当铺》非官方 iPad 移植与触控适配演示。
>
> 原作由 Questing Goose Studio 开发、tinyBuild 发行。游戏内容及相关权利归各自权利人，移植署名只代表本次适配工作。
>
> 本移植项目免费，仅作个人学习、技术研究与交流使用，不用于商业用途。请支持正版，在 Steam 购买原作。
>
> 当前 0.46.0/build6 已在 iPad Air 5、LiveContainer＋SideStore 环境下游玩，并完成保存、退出重进及日期、资金、背包核对。系统版本按测试者提供的信息记录为 iPadOS 27；其他设备与全部专项兼容性尚未逐项测试。
>
> 本帖分享实际演示和开发进展，暂不提供游戏安装包或完整游戏资源。原作可在 Steam 商店了解和购买：<https://store.steampowered.com/app/4348910/>
>
> 侵删：如权利人认为本项目涉及侵权，请联系海森堡，我会及时核实并下架相关内容。
>
> 联系方式：l3123109756@gmail.com
>
> Copyright © tinyBuild, LLC. All Rights Reserved. www.tinybuild.com

正文最后一行为视频政策指定版权声明，应保留。它是视频发布条件之一，不是完整 IPA 的授权证明。

## 申请原游戏移植与 IPA 分发许可

联系入口：

- `support@tinybuild.com`：Steam 商店数据和 tinyBuild 条款公开的支持邮箱，请求转交《Probably Stolen》的授权负责人及 Questing Goose Studio。
- [tinyBuild 联系页面](https://www.tinybuild.com/contact)
- `PR@tinybuild.com`：视频政策公开的媒体联系邮箱，适合视频政策问题；游戏包授权需要由有权决定的负责人回复。

请求中要让对方明确回答：

1. 是否允许基于现有 Windows 版本制作非官方 iPad 移植，包含触控适配、离线运行和存档兼容。
2. 是否允许公开分发包含原程序和资源的 IPA；允许的地区、渠道、期限、是否限正版持有者，以及对收费、广告、打赏的限制。
3. 是否允许发布适配源码、补丁或还原代码，各自可以公开到什么范围。
4. 是否允许使用游戏名称、图标、截图、原作署名和非官方标识；版本更新、撤下和终止分发时应如何处理。
5. 请确认回复人的授权范围，或把请求转交给可以作出决定的权利人。

待发送英文草稿（本轮只整理草稿，不代发）：

> **Subject:** Permission request — non-official iPad port of Probably Stolen
>
> Hello tinyBuild / Questing Goose Studio,
>
> I go by Heisenberg (海森堡). I have made a personal iPad adaptation of Probably Stolen, including touch controls and an offline build. The project was reconstructed from the existing Windows release rather than supplied official source code, and the resulting IPA contains game code and assets.
>
> Before publicly distributing it, I would like to request written permission from the relevant rights holder. Would you permit this adaptation and public redistribution of its IPA? My proposed release would be free of charge and clearly labelled as unofficial, with the original developer, publisher and required copyright notices retained.
>
> Please clarify any conditions on distribution channels, territories, ownership verification, monetization, use of game assets, and publication of adaptation code or patches. Please also confirm the scope of the rights you can authorize, or direct me to the appropriate rights holder.
>
> I can provide a private demonstration, build details, and a technical description if helpful.
>
> Thank you,
> Heisenberg / 海森堡
> Contact: l3123109756@gmail.com

收到明确回复后，把授权人的名称、日期、许可范围、渠道、地区、期限和撤下条件保存到项目交接记录；只按书面范围发布。

## 获得明确许可后使用的发包模板

以下只是待填模板，不能在许可尚未收到时使用：

> **《深空当铺》iPad 移植版 — 海森堡**
>
> 原作开发：Questing Goose Studio；发行：tinyBuild。
>
> 非官方 iPad 移植与触控适配：海森堡。
>
> 本移植项目免费，仅作个人学习、技术研究与交流使用，不用于商业用途。请支持正版，在 [Steam 商店](https://store.steampowered.com/app/4348910/)购买原作。
>
> 发布许可：［授权方、日期、可公开的许可凭据或说明、允许的渠道/地区/期限/限制］。
>
> 本次版本：［安装包版本 / build 号 / 对应源码提交］。
>
> 安装与已测环境：［IPA 实际安装条件、设备、系统和容器版本］。其他环境：［实际未测或已知问题］。
>
> 原作及随包内容的权利归各自权利人。完整版权、许可和修改记录：［随包文件或说明链接］。
>
> 侵删：如权利人认为本项目涉及侵权，请联系海森堡，我会及时核实并下架相关内容。
>
> 联系方式：l3123109756@gmail.com
>
> 安装包：［经授权的下载地址］；安装与存档说明：［链接］；问题反馈：l3123109756@gmail.com。

如果权利方只允许补丁或用户自备正版资源，应按该范围重新设计交付。补丁也必须确认是否含原代码、资源或受限内容，不能只改扩展名就当成可自由发布。

## 当前状态

- **已确认：** 原作开发者和发行商、tinyBuild 公开使用条款、视频政策、可用联系入口、非官方署名写法，以及 iPad Air 5 上 build6 的启动、游玩和保存重启反馈。
- **未通过公开发包条件：** 原游戏 IPA 和还原工程的公开改编、复制、分发授权尚未取得书面确认。
- **未执行：** 联系第三方、公开仓库、上传公开安装包、发布完整游戏资源。2026-11-05已获本批次私有构建授权，实际构建状态见交接记录。
