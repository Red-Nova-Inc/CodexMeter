<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/banner-dark.gif">
    <source media="(prefers-color-scheme: light)" srcset="docs/banner-light.gif">
    <img alt="CodexMeter" src="docs/banner-light.gif" width="740">
  </picture>
</p>

---

[English](README.en.md) · [更新记录](CHANGELOG.md) · [下载 Releases](https://github.com/Red-Nova-Inc/CodexMeter/releases)

**一个贴着 ChatGPT 窗口的 Windows Codex 额度观察台。**

**重点关注Plus用户所关心的5小时额度，告诉你在重置前应该怎么合理蹬完额度，并自动持续关注Tibo的重置消息。** 个人第三方小工具，不向远端存储个人额度数据或修改 ChatGPT 客户端。

![CodexMeter 中文贴边面板](docs/dock-zh.png)

## 功能
- **重点关注Plus用户所关心的5小时额度，告诉你在重置前应该怎么合理蹬完额度，并自动持续关注Tibo的重置消息**

以下都是AI说明的无关紧要的细节

- 直接读取当前 Windows 用户已登录 Codex CLI 的实际额度窗口：5 小时、周额度或周额度独有套餐；未知窗口不会当成零或无限。
- 剩余量、重置倒计时、1 / 7 / 30 天使用习惯预测、可能的周结余和完整短额度等价次数。经验换算系数可调，默认 6.5，不是官方固定比例。
- 靠窗口侧边显示，ChatGPT 前台可见、切换其他应用隐藏；点击回主面板。支持深色、浅色、自动外观和分别自定义 12 项颜色。
- 图标会眨眼、看向鼠标并轻歪头；可关闭，遵循系统动画设置。
- 可选随桌面 ChatGPT 启动：Windows 登录时仅等待，GPT 出现后再启动观察台。默认关闭。
- 主面板和贴边卡按时间列出 Tibo 已给出日期的每次未来重置，并保留最近一条历史。「上一次Tibo重置于」是公开消息（会注明第三方确认）；「上一次实际重置于」是本机周额度回升，显示首次观测时间，悬停可看采样区间。只发生5小时回满不算，未指定时刻的预告只标原时区日期。
- 中英文、DPI 自适应、托盘提醒、可选历史导入。

![主面板（模拟额度，不代表任何账户）](docs/dashboard.png)

<details><summary>查看深浅设置界面</summary>

![浅色](docs/light.png)
![深色](docs/dark.png)

</details>

## 安装和使用
1. Windows 10/11，.NET Framework 4.7.2+，已安装且登录的官方 Codex CLI（PATH 或 OpenAI/Codex/bin 安装目录）。在 Releases 下载便携 ZIP，完整解压到固定文件夹。EXE 未签名；请核对发布 SHA-256，按 Windows 安全提示自行决定是否运行。
2. 若旧版已启动，先从它的托盘菜单退出。运行 `CodexMeter.exe`。不使用账户或网络试用：运行 `Preview-Chinese.cmd` 或 `Preview-English.cmd`。
3. 「估算与提醒」可调 1/7/30 天观察期、提醒阈值及 30/60/90/180 秒查询间隔（默认 180；失败逐步延长）。样本不足可尝试「导入 App 历史额度」。历史导入须经同账号预览确认。
4. 「贴边设置」调外观、位置、是否显示、两套配色、吉祥物；关闭主面板只收进托盘。「退出」才结束观察台。
5. 若希望伴随 GPT 启动：「启动设置」勾选「随 ChatGPT 自动启动」并保存；仅对当前 Windows 用户生效。移动或升级后从新位置重新关联。主界面底部有 GitHub 和 Bilibili 图标及用户名，可点击直达。另可在「关于」复制网址。相关链接：本仓库与 [Bilibili](https://space.bilibili.com/79623209) 主页。

## 卸载
先取消「随 ChatGPT 自动启动」再退出并删除程序文件夹；若已删程序，Win+R → `shell:startup` 中仅删除名为 `CodexMeter - Launch with ChatGPT.lnk` 的快捷方式。旧记录保留在各版本的本地目录；只有不再需要时才手动删除 `%LOCALAPPDATA%\CodexMeter-0613`。新版可只读迁移旧状态，旧版不会被改写。Windows 任务管理器禁用启动项时需自行启用。

## 隐私和联网
- 实时查询启动本地官方 CLI `app-server`，调用 `account/rateLimits/read`。为了不把切换账号误报为重置，另用 `account/read` 从 CLI 在内存中取得账号标识（没有独立 ID 时使用邮箱），只把加本机随机盐后的标记写入本地额度记录，不记录明文 ID 或邮箱。程序不读取密码、认证令牌或 ChatGPT 对话；标准错误被丢弃，不输出给用户。CLI 本身遵循 OpenAI 的服务和隐私条款，查询可能使用网络。
- 可选历史导入在本地读取 Codex 事件文件（不是自动扫描）。仅保留 token_count 事件中额度时间戳、窗口、重置时间、余额与可用套餐标签；非目标行按字节跳过，不导出聊天文本、不保存完整日志、不上传。数据来源没有可靠账号标识；仅确认同账号后写入，最多最近 32 天并处理冲突。
- [NextReset](https://nextreset.org/developers/) 将同一次重置分为「已预告、正在推送、确认完成」。主面板和贴边卡同步显示；正在推送时先显示原帖时间，不必等所有人到账。只有可信数据给出截止时间才会显示预计完成，到点也不会自动变成已完成。确认、修订或撤回会更新同一条记录；24 小时没有进一步证据的推送不再常驻。
- 主 API 尚未确认推送完成时，CodexMeter 会核对两个网站的最新已确认重置网页记录，并匹配原始推送帖子及 UTC 时间。明确撤回优先，预测不会被当成已重置。
- 公告启动时检查，随后每约 5 分钟检查一次（手动刷新也遵循最低间隔）。[codex-reset.com](https://codex-reset.com/) 做备源，断网保留缓存。两站均不接收账户、额度或凭据，仅能看见普通网络请求的 IP 和 User-Agent。
- 自动外观只对识别出的前台桌面 GPT 窗口采样最多三个确认属于标题栏的像素（最多每 3 秒一次），不截图、不读聊天或按键；失败退回明确的 DWM 标题颜色或 Windows 应用主题。鼠标动画只使用卡片上的鼠标事件。
- 点击关于页外链或公告原文时才由系统打开浏览器。等待启动器不联网、不读取聊天或凭据。

## 已知限制
非原生 ChatGPT 插件，不支持浏览器标签；识别依赖桌面应用可执行文件和窗口身份，ChatGPT 改版可能需更新。标题栏与内容主题不同或不支持识别时请选择手动深浅。Pro 周额度等窗口按实际返回适配，真实 Pro 账户未测试。缓存不是新读数。预测是估计，不应为消耗额度而强行用完。历史不完整时拒绝假精度。备用源文字识别可误报或漏报；通告发布时间为外部源的发帖时间，截止时间只在原文包含可识别的明确时区表述时显示。自动启动依赖 Windows 启动项与固定路径，未实际重启验证。

## 从源码构建
在 Windows PowerShell 中进入 `src` 后运行 `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1`（仅当前子进程，非永久更改策略）。需系统 .NET Framework 编译器，生成 `src\CodexMeter.exe` 和 `src\assets\CodexMeter.ico`。没有 NuGet 或第三方编译依赖。不承诺二进制逐字节重现，PE 时间戳、编译器和 GDI 渲染版本会影响哈希。

离线检查：在 src 目录运行 `& .\CodexMeter.exe --self-test | Out-Host`，其余参数：`--lifecycle-tests --reset-observation-tests --provider-tests --footer-tests --about-tests --startup-tests --mascot-tests --theme-tests --refresh-tests --habit-tests --window-tests --import-tests --dock-tests --zorder-tests --portrait-tests --timeline-tests --dpi-tests --alpha-tests`，每项分别运行。自动启动测试只在隔离桌面使用临时快捷方式。演示预览不需要账号；实机真实查询需自行确认。

## 声明
个人独立项目。第三方图片素材及商标权利归各自权利人；请按适用权利使用。项目尚未选定代码许可证；公开可阅不等于许可复制、修改或再发布。
