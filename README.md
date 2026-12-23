# SuperStar Studio 社区版

Windows 桌面学习工作台，支持学习通、WE Learn 和智慧树。可在同一窗口切换项目、设置参数、查看运行进度和分步教程。

[**下载 Windows x64 安装包**](https://github.com/c2256578560-bot/SuperStar-Studio/releases/download/v1.4.1/SuperStar-Studio-1.4.1-win-x64.exe) · [发行说明与校验文件](https://github.com/c2256578560-bot/SuperStar-Studio/releases/tag/v1.4.1) · [全部插件与第三方组件来源](notices/PLUGIN-SOURCES.md)

## 快速开始

1. 在 Windows 10 2004 或更高版本的 64 位系统上运行安装包。安装程序未签名，可使用发行页的 SHA256SUMS.txt 核对下载文件。
2. 打开「SuperStar Studio 社区版」，进入「工作台」。选择左侧项目，右侧显示该项目的使用教程。
3. 先核对来源，再点「下载项目」。首次启动可能联网安装运行环境和依赖。部分功能需要 Chrome 或手机扫码，本地 AI 模型首次使用时另外下载约 1.12 GB。
4. 可先用 PyTorch 的 nn_conv.py 测试，无需平台账号。其他项目请按各自页面的提示登录。运行区会显示实际步骤、耗时和可用的计数。平台完成记录请在官网核实。

## 首次使用 Auto_WeLearn

1. 在「工作台」右上角打开 **Auto_WeLearn**，也可从「插件市场」选择它。
2. 确认信任 [jhl337/Auto_WeLearn](https://github.com/jhl337/Auto_WeLearn/releases) 后点「下载并启动」。Studio 从原仓库下载 WeLearn.Helper.exe，显示下载量和百分比，核对大小及 SHA-256 后自动打开独立窗口。账号操作在该窗口内完成。
3. 以后点「一键启动」复用本地文件。若校验失败，Studio 会重新下载。网络中断后可重试续传，主动取消会清理临时文件。
4. 页面打开时检查最新正式版，也可点「检查更新」。检测到不同的已校验发行记录后，点「更新并启动」。请先关闭正在运行的独立窗口。

安装目录为 %LOCALAPPDATA%\SuperStar\Community\Auto_WeLearn。当前已核验的 [v1.0b](https://github.com/jhl337/Auto_WeLearn/releases/tag/v1.0b) 约 30.6 MB。校验确认文件与发布记录一致，不保证第三方代码安全。若 GitHub API 限流，将优先核对上游发行页，无法取得新版本校验值时不会自动安装未知版本。

## 七个项目及作者

| 项目 | 上游作者与原仓库 | 工作台提供的操作 |
|---|---|---|
| PyTorch 教程 | [xiaotudui/pytorch-tutorial](https://github.com/xiaotudui/pytorch-tutorial) | 切换示例、设置线程和随机种子、查看张量输出 |
| 学习通课程 | [lispringing/SuperStar](https://github.com/lispringing/SuperStar) | 登录、选择课程、调整参数、查看章节进度 |
| 学习强国 | [TechXueXi/TechXueXi](https://github.com/TechXueXi/TechXueXi) | 扫码登录、查询积分、选择模块 |
| 课程活动 | [LnYo-Cly/ChaoXingAutoSign](https://github.com/LnYo-Cly/ChaoXingAutoSign) | 进入官方课程和活动页面，本人确认签到 |
| 图书馆座位 | [bear-zd/ChaoXingReserveSeat](https://github.com/bear-zd/ChaoXingReserveSeat) | 填写座位与时间、核对后提交一次预约 |
| 本机课程服务 | [Dainoar/SuperAutoStudy](https://github.com/Dainoar/SuperAutoStudy) | 设置端口、启动服务、选择课程、停止服务 |
| 网页增强 | [lifegpc/fuckchaoxing](https://github.com/lifegpc/fuckchaoxing) | 加载网页内容脚本、设置首页和缩放 |

感谢以上项目的作者，以及 [SSmJaE](https://github.com/SSmJaE/WELearnHelper)、[BeefChan](https://github.com/BeefChan/WELearnHelper-BeefChan)、[OCS](https://github.com/ocsjs/ocsjs) 和 [perhaps-yo](https://github.com/perhaps-yo/zhihuishu)。具体版本、许可证、其他参考仓库和改动范围见[来源清单](notices/PLUGIN-SOURCES.md)，安装目录的 notices 文件夹也有副本。

## 发布范围与使用提醒

- 社区版的学习通网页入口使用 OCS。SuperStar 通过工作台单独下载。安装包未包含原生 CXCore 和未经核实的 Auto_WeLearn.exe。
- 工作台可以安装、构建和运行第三方代码。按需下载的上游版本可能变化，第三方项目可能接收账号信息、保存登录状态或访问网络。请仅使用可信项目，遵守学校及平台规则。
- 运行中点「停止」可结束当前进程或关闭官网窗口。已经提交的操作不会自动撤销。
- 本仓库提供工作台和适配层源码、打包脚本以及预编译的 StudioBase.dll。基础桌面宿主没有提供完整源码。第三方组件按各自许可使用。仓库未对其余代码另行授予开源许可。

## 构建

使用 Windows x64、.NET Framework 4.8 和 Inno Setup，确保 ISCC.exe 可在 PATH 中找到。双击 [studio/build.cmd](studio/build.cmd) 生成 studio/projects 目录和 release 下的安装包。构建使用仓库中的 Mono.Cecil 0.11.6、StudioBase.dll 和微软 WebView2 引导程序。

如需反馈，请在 [Issues](https://github.com/c2256578560-bot/SuperStar-Studio/issues) 提供系统版本、项目名和脱敏后的错误信息。请勿上传密码、登录二维码、Cookie 或个人课程记录。

