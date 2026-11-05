# build8 首次启动说明产物核验

- 源码：`9e5a299afefcd3e63018b34c3cd31e99f40545dc`。
- 成功运行：[41998620852](https://github.com/XZX317568/probably-stolen-ios/actions/runs/41998620852)。
- IPA：`D:/Documents/深空当铺/build-delivery/heisenberg-0.46.0-8/ProbablyStolen-unsigned.ipa`，249,589,359字节。
- `run.json`是终态记录；`artifacts.json`是下载时的artifact清单。
- `ipa-check.json`是本机下载后对ZIP/CRC、plist、ARM64头、13本地bundle、IL2CPP说明字符串及云端字节数/源提交的检查。
- `diagnostics/`保留Unity导出、结构、输入状态机、本地化与AOT报告。Shader worker完整日志只保留本地，按既有忽略规则不提交。
- `xcode/`包含Xcode16.2版本、设备Release设置、编译日志、xcresult和云端签名/IPA检查。
- Xcode编译/平台下载日志和SDK清单已规范换行并去掉行尾空格，原始下载文件保留在`D:/Documents/深空当铺/work/portnotice8-raw-logs/`；没有更改日志信息或构建结果。

Windows首次弹窗中英文4:3画面、真实触点确认与冷重启证据见`../portnotice5/`。build8的iPad安装及硬件触点尚未执行；build6的用户真机反馈单独记录在`../../HANDOFF.md`。
