# Probably Stolen —— iOS 未签名 ipa 构建与安装指南

> 目标：把 Unity 2021.3.45f2 的 Windows 游戏 **Probably Stolen** 移植到越狱 iPad，
> 用 GitHub Actions 的 macOS runner 产出 **未签名 ipa**，在越狱设备上直接安装。
> 本机（Windows）只负责准备工程和跑 Windows 版自测，**不装 Unity、不需要 Mac**。

本工程目录：`D:/Documents/深空当铺/ios-port/`（下称“工程根”）

适配层新增内容（都是新增文件，不碰原有 Assets/Scripts 与 Assets/Plugins）：

| 路径 | 作用 |
| --- | --- |
| `Assets/iOSPort/Scripts/TouchInputBridge.cs` | 触屏 → 鼠标/键盘适配层（单指左键、长按右键、双指缩放=滚轮、双指拖动=平移、右下角虚拟按钮条） |
| `Assets/iOSPort/Editor/IOSBuildSetup.cs` | 一键 Apply PlayerSettings + 命令行 `-executeMethod IOSBuildSetup.BuildIOS` 构建 |
| `Assets/iOSPort/Editor/IOSAddressablesConfig.cs` | 反射修正 Addressables 的 LocalBuildPath / LocalLoadPath |
| `.github/workflows/ios.yml` | CI：Unity 导出 Xcode 工程 → xcodebuild → ldid → 打包 ipa |
| `docs/IOS-BUILD.md` | 本文档 |

---

## A. 本机 Windows：装 Unity、打开工程、出 Windows 版自测

这一步的目的是**在花时间上 CI 之前**，先确认还原出来的工程能编译、能跑，
并且适配层代码没有语法错误。

### A.1 安装 Unity 2021.3.45f2

1. 装 Unity Hub：<https://unity.com/download>
2. Hub → **Installs** → **Install Editor** → **Archive** → 找到 **2021.3.45f2** → 安装。
   安装时在模块列表里**必须勾选**：
   - **Windows Build Support (IL2CPP)** ← 出 Windows 版自测用
   - **iOS Build Support** ← 其实 Windows 上装了也用不了（iOS 导出要 macOS），
     但勾上可以让编辑器识别 iOS 相关 API，减少脚本编译差异

   > 磁盘预算：约 12 GB。工程本身约 500 MB。

3. **验证**：
   ```powershell
   Get-ChildItem 'C:\Program Files\Unity\Hub\Editor\2021.3.45f2\Editor\Unity.exe'
   ```
   有输出即成功。若装在别处，后续命令里的路径请按实际替换。

   **常见报错**：
   - Hub 里找不到 2021.3.45f2 → 必须先点 **Archive** 标签页，默认列表只显示 LTS 最新几个。
   - 装完缺少 `Windows Build Support (IL2CPP)` → 回到 Hub → Installs → 该版本右侧齿轮 → Add modules 补装。

### A.2 打开工程

1. Unity Hub → **Add** → **Add project from disk** → 选 `D:\Documents\深空当铺\ios-port`
2. 用 2021.3.45f2 打开。首次打开会重新导入全部资源并生成 `Library/`，
   **耗时 10~40 分钟**（本工程含 934 个反编译脚本 + 500MB 美术资源），期间 CPU/磁盘会很忙，属正常。
3. 打开过程中 Console 里出现大量 `The referenced script on this Behaviour is missing`
   或 `Scripts have compiler errors` 时，先等导入结束再判断。

**验证成功**：
- 顶部菜单出现 **Tools / iOS Port** 三个子项（说明两个 Editor 脚本编译通过）。
- Console 里 **没有** 以 `Assets/iOSPort/` 开头的红色错误
  （原有 Assembly-CSharp 的历史遗留警告可以忽略）。

**常见报错**：
- `Assets/iOSPort/Editor/IOSBuildSetup.cs(...): error CS0234: 命名空间“Directory”中不存在类型...`
  → 这是本工程特有的坑：游戏代码里存在 `namespace Directory.Item.Behaviour.Target`，
  会遮蔽 `System.IO.Directory`。适配层已经用 `global::System.IO.Directory` 全限定修好；
  若你自己加代码踩到同样的坑，照此写法即可。
- `error CS0246: 未能找到类型或命名空间名 AddressableAssetSettings`（或类似）→
  **不应该出现**。`IOSAddressablesConfig.cs` 全程用反射，绝不 `using UnityEditor.AddressableAssets`。
  如果你改成了直接 using，请改回去：本工程的 `Packages/manifest.json` 里**没有** addressables 包，
  只有 `Assets/Plugins/Unity.Addressables.dll` 运行时 DLL，没有编辑器程序集。
- `error CS1703: 已导入具有相同标识的多个程序集` → `Assets/Plugins` 下有重复 DLL，
  检查是否有人把 `Assembly-CSharp.dll` / `UnityEngine.dll` 之类塞进去了。
- 打开时提示 “Enter Safe Mode?” → 选 **Ignore**（不要进 Safe Mode，否则脚本不编译，菜单也不会出现）。

### A.3 Apply Player Settings

菜单 **Tools / iOS Port / Apply Player Settings**。

它一次性设置：

| 项 | 值 |
| --- | --- |
| Product Name | Probably Stolen |
| Application Identifier (iOS) | `com.qqg.probablystolen` |
| Target minimum iOS Version | `12.0` |
| Scripting Backend | IL2CPP |
| Architecture | ARM64 |
| SDK Version | Device SDK |
| Target Device | iPhone + iPad |
| Graphics API | Metal（唯一） |
| 屏幕方向 | Landscape Left + Landscape Right（竖屏全部关闭） |
| Requires Full Screen | true |
| Api Compatibility Level | .NET Standard 2.0 |
| Strip Engine Code | false |

**验证**：`Edit → Project Settings → Player → iOS` 逐项对照上表；
Console 里会打印 `[iOSPort]` 开头的逐条设置日志。

**常见报错**：
- 菜单点了没反应 → Editor 脚本没编译通过，回 A.2 看 Console。
- 个别项报 `LogWarning` 而非直接设置成功（例如 `SetArchitecture`、`stripEngineCode`）
  → 这些是跨 Unity 版本签名不一致的 API，适配层用反射兜底；只要 Player Settings 面板里显示的值正确即可。
- `ProjectSettings.asset` 改完想撤回 → 该操作会写盘，**建议先把 `ProjectSettings/` 目录备份一份**。

### A.4 先出 Windows 版自测

菜单 **File / Build Settings** → 平台选 **Windows, Mac, Linux** → Target Platform **Windows** →
Architecture **x86_64** → **Build**，输出到例如 `D:\Documents\深空当铺\build-win\ProbablyStolen.exe`。

**验证**（这是整套移植方案里最关键的一步）：

1. 游戏能进主菜单（EmporiumMenu），能进 InventoryScene。
2. **鼠标左键拖拽**能移动/拿取物品。
3. **鼠标右键**能用（对应长按手势）。
4. **滚轮**能缩放/滚动（对应双指捏合）。
5. **长按 0.4 秒**在 Windows 上应该出现右键效果（适配层在非触摸平台也走同一套手势状态机，
   由 `Input.GetMouseButton(0)` 兜底，方便本机验证）。
6. 右下角**虚拟按钮条**（ESC / OK / RMB）应该可见且可点。
   若不想看，把 `TouchInputBridge` 的 `showButtonBar` 设为 false。

**常见报错**：
- 构建报 `IL2CPP 构建失败` → 多半是缺少 Visual Studio C++ 生成工具；但本工程原本就是 Mono 打包，
  也可以先在 **Player Settings → Other Settings → Scripting Backend** 切回 **Mono** 出 Windows 版自测，
  iOS 那边 CI 会由 `IOSBuildSetup.ApplyPlayerSettings()` 重新设回 IL2CPP。**两者互不影响**。
- 游戏里输入全无反应 → 检查 `TouchInputBridge` 是否真的被创建：Console 应有一行
  `[iOSPort] TouchInputBridge 已启动`。
  它通过 `[RuntimeInitializeOnLoadMethod]` 自动创建，**不需要**改场景文件。
- 有输入但右键/滚轮无效 → 说明游戏走的是原生 `Input`。本工程绝大多数输入经过
  `Assets/Scripts/Assembly-CSharp/InputActionManager.cs` 门面，但仍有个别地方直连。
  这种情况下需要在适配层挂一个全局同名 `Input` 垫片（见 `TouchInputBridge.cs` 文件头注释里的示例），
  把调用转发到 `TouchInputBridge.GetMouseButton(int) / GetKey(KeyCode)` 等静态方法。

---

## B. 推送到 GitHub 并配置 secrets

### B.1 建仓库并推送

1. GitHub → **New repository** → 名字随意（例如 `probably-stolen-ios`）→ **Private**（推荐，含游戏资源）。
2. 在工程根执行：
   ```powershell
   cd D:\Documents\深空当铺\ios-port
   git init
   git add .
   git commit -m "iOS port: touch bridge + build setup + CI"
   git branch -M main
   git remote add origin https://github.com/<你的用户名>/probably-stolen-ios.git
   git push -u origin main
   ```

**注意**：工程约 500 MB+，单个 `Assets/Scenes/InventoryScene.unity` 就有 12 MB。
GitHub 单文件上限 100 MB，本工程最大文件未超限，可以直接推。
如果 `Library/`、`build/`、`.vs/` 等被误加进去，强烈建议在工程根放一个 `.gitignore`：

```gitignore
Library/
Temp/
Obj/
Build/
build/
Logs/
UserSettings/
.vs/
*.csproj
*.sln
```

**验证**：`git status` 干净；GitHub 网页上能看到 `.github/workflows/ios.yml`。

**常见报错**：
- `remote: error: GH001: Large files detected` → 有超过 100 MB 的文件，用 `git lfs track` 或剔除。
- `fatal: refusing to merge unrelated histories` → 远端已有提交，用 `git pull --allow-unrelated-histories`。

### B.2 配置 3 个 secret

仓库网页 → **Settings → Secrets and variables → Actions → New repository secret**：

| Secret | 内容 | 从哪来 |
| --- | --- | --- |
| `UNITY_EMAIL` | Unity 账号登录邮箱 | <https://id.unity.com> 的登录邮箱 |
| `UNITY_PASSWORD` | Unity 账号密码 | 同上。**开了 2FA 必须先关**，否则 CI 卡在激活 |
| `UNITY_LICENSE` | .ulf 许可证文件的**全部文本** | 见下方流程 |

**获取 `UNITY_LICENSE` 的标准流程（GameCI 手动激活）**：

1. 临时加一个 `.github/workflows/activation.yml`（内容用 GameCI 官方模板），触发后下载
   `Unity_v2021.3.45f2.alf` 这个 artifact。
2. 打开 <https://license.unity3d.com/manual>，上传 .alf，选 **Unity Personal**（或 Pro），
   下载得到的 `.ulf`。
3. 用文本编辑器打开 .ulf，**整段**（含开头的 `<?xml ...?>` 与结尾 `</root>`）粘贴进 `UNITY_LICENSE`。
4. 激活完可以把 `activation.yml` 删掉。

**验证**：`Settings → Secrets → Actions` 列表里三个名字都在（值不可见是正常的）。

**常见报错**：
- `License is not valid for this machine` → .ulf 绑定了机器指纹。
  重新走一遍手动激活流程；或者去买/用一个 Pro 版 `UNITY_SERIAL`（更稳，GameCI 有专门支持）。
- `Invalid credentials` → 邮箱密码错，或账号开了 2FA。
- 免费版许可证**每 3 天左右需要重新激活**，CI 报许可证错误时重走一遍 B.2 即可。

---

## C. CI 出未签名 ipa

### C.1 触发

仓库 → **Actions** → 左侧 **iOS Unsigned Build** → **Run workflow**（选 main 分支）。
或者推一个 `ios-*` 标签：`git tag ios-1 && git push origin ios-1`。

### C.2 关于 runner：**必须先解决 Unity 安装**

`.github/workflows/ios.yml` 里写了 `runs-on: macos-14`。
**GitHub 托管的 macos-14 runner 没有预装 Unity**，而 `game-ci/unity-builder@v4`
在 macOS 上不会像 Docker 那样自动拉镜像，它直接用 runner 本地的 Unity。
所以第一次跑，**Preflight 步骤会失败并打印安装说明**，这是预期行为，不是 bug。

两条路，任选一条：

**路 1（推荐）：自建 macOS runner**

- 找一台 Mac（M1/M2/M3 或 Intel 都行，macOS 12+）。
- 装 Unity Hub → 装 **2021.3.45f2** → 模块勾选 **iOS Build Support**。
- 装 Xcode（App Store，选最新稳定版），执行一次 `sudo xcodebuild -license accept`。
- GitHub 仓库 → Settings → Actions → Runners → New self-hosted runner → 按提示在 Mac 上跑注册命令。
- 把 `ios.yml` 里的 `runs-on: macos-14` 改成 `runs-on: self-hosted`。
- 好处：Unity 和 Xcode 装一次一直用，单次构建能从 60+ 分钟降到 10 分钟左右，也不吃 Actions 额度。

**路 2：在 workflow 里装 Unity（纯托管 runner）**

在 `Preflight` 步骤之前插入：

```yaml
      - name: Install Unity 2021.3.45f2
        run: |
          set -euo pipefail
          brew install --cask unity-hub
          '/Applications/Unity Hub.app/Contents/MacOS/Unity Hub' -- --headless install \
            --version 2021.3.45f2 --changeset <该版本的 changeset> --module ios
```

`changeset` 在 <https://unity.com/releases/editor/archive> 找到 2021.3.45f2 对应的一串哈希
（形如 `a0d1b2c3d4e5`）。

缺点：每跑一次都要下载 3~5 GB，加上 Unity 个人版许可激活，单次构建 60~90 分钟，
并且 Hub 无头安装偶尔会被 Unity 官方限流。

### C.3 workflow 每一步在做什么

| 步骤 | 说明 | 失败时看什么 |
| --- | --- | --- |
| Checkout | 拉代码（`fetch-depth: 1`） | 网络 |
| Cache Unity Library | 缓存 `Library/`，大幅缩短导入 | 缓存 miss 只是变慢，不失败 |
| Preflight | 检查 Unity 2021.3.45f2 + iOSSupport 是否在位 | 见 C.2 |
| Unity build | `game-ci/unity-builder@v4`，`buildMethod: IOSBuildSetup.BuildIOS` | Unity 日志，`[iOSPort]` 前缀 |
| Verify Xcode project | 确认 `build/ios/UnityProject/Unity-iPhone.xcodeproj` 存在 | Unity 是否真的导出成功 |
| xcodebuild | **不签名**编译 Release | Xcode 编译错误 |
| Locate built .app | 找 `*.app` | 编译产物路径变化 |
| ldid | `brew install ldid`，给主可执行文件 + 所有 Mach-O 打伪签名 | 见下 |
| Package ipa | `Payload/` 结构 + `zip` → `ProbablyStolen-unsigned.ipa` | 结构是否对 |
| Upload artifact | 上传 ipa | 保留 30 天 |

关键命令（与 workflow 完全一致，可本地复现）：

```bash
xcodebuild \
  -project build/ios/UnityProject/Unity-iPhone.xcodeproj \
  -scheme Unity-iPhone \
  -configuration Release \
  -sdk iphoneos -destination 'generic/platform=iOS' \
  -derivedDataPath ./build \
  CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO \
  CODE_SIGN_IDENTITY="" EXPANDED_CODE_SIGN_IDENTITY="" \
  DEVELOPMENT_TEAM="" PROVISIONING_PROFILE_SPECIFIER="" \
  ONLY_ACTIVE_ARCH=NO \
  build
```

### C.4 验收标准

**验证**：
1. Actions 页面该次 run 全绿，最后一步 **Upload ipa artifact** 成功。
2. run 页面底部 **Artifacts** 里有 `ProbablyStolen-unsigned-<构建号>`，下载得到 .zip，
   解压后是 `ProbablyStolen-unsigned.ipa`（约 300 MB~1 GB）。
3. 本地检查结构（Windows 上用 7-Zip 打开 ipa）：
   ```
   Payload/Unity-iPhone.app/Info.plist
   Payload/Unity-iPhone.app/Unity-iPhone
   Payload/Unity-iPhone.app/Data/...
   ```
   第一层**必须**是 `Payload/`，且里面**只有一个** .app。多一层或少一层都装不上。

**常见报错**：

| 报错 | 原因 | 处理 |
| --- | --- | --- |
| `Runner 上没有 Unity 2021.3.45f2` | 见 C.2 | 选自建 runner 或加安装步骤 |
| `Unity license activation failed` | 许可证过期/2FA | 重走 B.2 |
| `error: Signing for "Unity-iPhone" requires a development team` | 少了 `CODE_SIGNING_ALLOWED=NO` 或 `DEVELOPMENT_TEAM=""` | 检查 xcodebuild 参数是否被改动 |
| `The following build commands failed: PhaseScriptExecution` | Unity 的 MapFileParser.sh 权限/编码问题 | 给 .sh 加可执行位（chmod +x） |
| `clang: error: linker command failed ... armv7` | 架构没设成只 ARM64 | 确认 A.3 的 ARM64 生效；xcodebuild 加 `ARCHS=arm64` |
| `ld: framework not found X` | 某个 DLL 缺 iOS 版实现 | 在 `Assets/Plugins/<dll>.meta` 里关掉 iOS 平台的勾选 |
| ipa 能装但白屏/闪退 | Addressables 路径不对 | 回 A.3 点 **Tools / iOS Port / Fix Addressables Paths**，再重跑 CI |

---

## D. 越狱 iPad 安装未签名 ipa

两种方式二选一。**AppSync Unified** 更“通用”（配合 Filza 等工具），
**TrollStore** 更省事（直接点开装，但要求特定 iOS 版本 + 支持 CoreTrust 漏洞）。

### D.1 前置：确认越狱状态

**验证**：iPad 上能看到 **Sileo** 或 **Zebra** 或 **Cydia** 图标，说明有包管理器（越狱成功）。
在 **NewTerm** 里执行 `uname -a` 能看到 `Darwin ... arm64`。

支持范围参考：
- **TrollStore**：iOS 14.0 beta 2 ~ 16.6.1、17.0（部分 15.x/16.x 需特定安装器）。**超出范围用不了**。
- **AppSync Unified**：几乎所有越狱版本都可用，需 A12+ 设备在 iOS 14+ 上使用 unc0ver / Dopamine / palera1n 等。

### D.2 方式一：AppSync Unified（去签名校验安装）

AppSync Unified 的作用是**移除系统对签名和 provisioning profile 的校验**，
装好之后任何 ipa 都能被正常安装。

1. **添加源并安装**
   - Sileo/Zebra → Sources → 添加 `https://cydia.akemi.ai/`（Karen/あかね 的源）
   - 搜索 **AppSync Unified** → Install → 重启 SpringBoard（respring）
2. **验证**
   - 装完在 Sileo 的 **Installed** 里能看到 `AppSync Unified`。
   - 打开终端执行 `dpkg -l | grep appsync`，应显示 `ii  ai.akemi.appsyncunified ...`。
3. **把 ipa 传到 iPad**
   - AirDrop / iCloud Drive / 局域网 `python -m http.server` 都行。
   - 推荐放 `/var/mobile/Documents/`（Filza 里能直接看到）。
4. **安装**
   - 用 **Filza** 打开 ipa → 右上角 **Install**（Filza 会调 appinst / ipainstaller）。
   - 或者命令行：
     ```bash
     ipainstaller /var/mobile/Documents/ProbablyStolen-unsigned.ipa
     # 或
     appinst /var/mobile/Documents/ProbablyStolen-unsigned.ipa
     ```
5. **信任（首次启动可能需要）**
   - 设置 → 通用 → VPN 与设备管理 → **开发者 App** → 信任对应描述文件。
   - **注意**：我们这是**完全未签名**的 ipa，AppSync 装完通常**不需要**这一步。
     如果系统仍要求设备管理信任，说明 ipa 里残留了 `embedded.mobileprovision`，
     CI 的 **Package unsigned ipa** 步骤已经会删掉它，重跑 CI 拿新包即可。

**验收**：主屏出现 **Probably Stolen** 图标，启动后进入横屏菜单界面，触摸能操作。

**常见报错**：
| 现象 | 原因 | 处理 |
| --- | --- | --- |
| 安装报 `Application is missing the application-identifier entitlement` | AppSync 没装好 / 没生效 | 重装 AppSync Unified 并 respring |
| 安装报 `The application was not installed because it is not signed` | AppSync 未生效 | 同上；确认源地址是 cydia.akemi.ai |
| 安装报 `installd: Failed to verify code signature` | ipa 结构不对（多了一层目录） | 回 C.4 检查 `Payload/` 结构 |
| 装上但闪退 | 见 D.4 | |

### D.3 方式二：TrollStore（永久签名，最省事）

TrollStore 利用 CoreTrust 漏洞，让系统**认可**自定义签名，因此不会 7 天掉签。

1. **安装 TrollStore**
   - 视 iOS 版本选装法，官方仓库：<https://github.com/opa334/TrollStore>
     - iOS 14.0 ~ 15.x：用 **TrollInstaller** / Jailbreaks 方式
     - iOS 15 ~ 16.6.1：用 **TrollInstallerMDC**（需要设备上有特定 App，如 MangaReader / iOS Photo）
     - iOS 16.x 部分版本：用 **TrollStar**
   - 装好后主屏有 **TrollStore** 图标。
2. **验证 TrollStore 可用**
   - 打开 TrollStore → Settings 页 → 能看到 **Enable JIT**、**Ldid** 等选项，
     且 **Installed Apps** 列表能正常加载。
3. **安装 ipa**
   - 把 `ProbablyStolen-unsigned.ipa` 传到 iPad（AirDrop/Filza/iCloud）。
   - 两种触发方式：
     - **分享菜单**：在 Filza 里点 ipa → Share → **TrollStore**；
     - **TrollStore 内**：右上角 **+** → 选 ipa 文件。
   - TrollStore 会自动用内置 ldid 做伪签名并安装。
4. **验收**：主屏出现 **Probably Stolen**，且 TrollStore 的 Installed Apps 里也能看到它（带 Uninstall 按钮）。

**为什么 CI 里要先 `ldid -S`**：
TrollStore 要求被安装的 Mach-O 至少有一个**合法的伪签名**。完全裸文件在部分版本上会报
`Code signature invalid`。workflow 里的 **Pseudo-sign with ldid** 步骤就是干这个的：
对 `Payload/Unity-iPhone.app/Unity-iPhone` 以及所有 Framework/插件里的 Mach-O 执行 `ldid -S`。

**常见报错**：
| 现象 | 原因 | 处理 |
| --- | --- | --- |
| TrollStore 报 `Code signature invalid` | 可执行文件没被 ldid 签过 | 检查 CI 的 ldid 步骤是否成功；本地可手动 `ldid -S Payload/Unity-iPhone.app/Unity-iPhone` 后重新 zip |
| TrollStore 报 `This app requires a newer iOS version` | Info.plist 的 MinimumOSVersion 高于设备 | A.3 里把 iOS Target 调低（例如 11.0），重跑 CI |
| TrollStore 图标不出来 | iOS 版本不在支持范围 | 改用 D.2 的 AppSync 方式 |
| 安装成功但点开闪退 | 见 D.4 | |

### D.4 装上但启动立刻闪退：怎么定位

1. **看设备日志**（Mac 上）：
   ```bash
   idevicesyslog | grep -i -E 'Probably|Unity|crash'
   ```
   没有 Mac 的话用 iPad 上 Filza 看 `/var/log/`，或者 Sileo 装 **Cr4shed** / **CrashReporter**。
2. **最常见 3 个原因**：
   - **Addressables 找不到资源** → 日志里 `Cannot map build path to load path` 或 `RemoteProviderException`。
     处理：A.3 里点 **Tools / iOS Port / Fix Addressables Paths**，确认 StreamAssets 里真的有 `aa/` 目录，重跑 CI。
   - **缺 iOS 平台的原生插件** → 有些 DLL/.a/.framework 只有 Windows 版。日志里 `DllNotFoundException`。
     处理：在 `Assets/Plugins/<xxx>.meta` 里**取消勾选 iOS**（Unity 的 Plugin Inspector）。
   - **Metal 初始化失败** → 日志里 `Failed to initialize graphics`。
     处理：确认 A.3 里 Graphics API 只留 Metal；更老的设备可临时试 OpenGLES3（不推荐）。
3. **触摸无反应**：
   - 日志里应有一行 `[iOSPort] TouchInputBridge 已启动`。
   - 没有 → `Assets/iOSPort/Scripts/TouchInputBridge.cs` 没被编译进包（检查是否在 `Assets/` 下、有没有 .meta、Console 有无编译错误）。
   - 有但操作不灵 → 回 A.4 最后一条的说明，考虑加全局 `Input` 垫片。

---

## 附录：速查

```powershell
# 本机（Windows）出 Windows 版自测
#   Unity 菜单：File → Build Settings → Windows → Build

# 无界面批量模式（用于验证脚本能跑通/看日志；注意 BuildIOS 目标平台固定是 iOS）
& 'C:\Program Files\Unity\Hub\Editor\2021.3.45f2\Editor\Unity.exe' `
  -batchmode -quit -nographics `
  -projectPath 'D:\Documents\深空当铺\ios-port' `
  -executeMethod IOSBuildSetup.BuildIOS `
  -logFile 'D:\Documents\深空当铺\build-ios.log'
```

**关键前提回顾**：
1. 本机只要 Unity 2021.3.45f2，**不需要** Mac、不需要 Xcode。
2. iOS 的 Xcode 导出**只能**在 macOS 上做，所以必须走 CI 或自建 Mac。
3. GitHub 托管 runner **不自带 Unity**，要么自建 runner，要么在 workflow 里加安装步骤。
4. 未签名 ipa 在越狱设备上装，靠的是 **AppSync Unified（去校验）** 或 **TrollStore（伪签名被系统认可）**。
