# 插件与第三方组件来源

SuperStar Studio 社区版 1.4.2 是独立的 Windows 工作台。原作者保留各自项目的权利，项目链接不代表官方合作或背书。

## 工作台的七个入口

| 入口 | 原作者与仓库 | 集成方式 | 上游许可证 |
|---|---|---|---|
| 卷积与张量 | [xiaotudui / pytorch-tutorial](https://github.com/xiaotudui/pytorch-tutorial) | 按需获取 README 和 src 下的 Python 示例，不打包数据集及权重 | 未识别 |
| 课程学习 | [lispringing / SuperStar](https://github.com/lispringing/SuperStar) | 按需获取，Studio 适配选课、运行参数和章节事件，跳过作业 | 未识别 |
| 扫码学习 | [TechXueXi / TechXueXi](https://github.com/TechXueXi/TechXueXi) | 按需获取，扫码页、积分和模块状态 | LGPL-3.0 |
| 课程活动 | [LnYo-Cly / ChaoXingAutoSign](https://github.com/LnYo-Cly/ChaoXingAutoSign) | 参考课程与活动页面结构，Studio 打开官网，由本人确认签到，不执行原始签到脚本 | 未识别 |
| 座位预约 | [bear-zd / ChaoXingReserveSeat](https://github.com/bear-zd/ChaoXingReserveSeat) | 按需获取，登录和单次预约提交前确认，关闭自动滑块 | 未识别 |
| 课程服务 | [Dainoar / SuperAutoStudy](https://github.com/Dainoar/SuperAutoStudy) | 按需构建 Java 服务，绑定本机地址，使用临时 H2 数据库 | Apache-2.0 |
| 网页增强 | [lifegpc / fuckchaoxing](https://github.com/lifegpc/fuckchaoxing/releases/tag/v1.1.6) | 下载 v1.1.6 CRX，在本机迁移匹配的内容脚本，未迁移后台功能 | GPL-3.0 |

除标明固定版本的项目外，下载内容可能随上游默认分支变化。上表根据发布时 GitHub 仓库元数据整理。“未识别”不代表允许再分发。下载、修改或再次分享前请查看上游最新说明。

## 随安装程序提供的网页组件

- [SSmJaE / WELearnHelper v1.1.0](https://github.com/SSmJaE/WELearnHelper/tree/3dddb2af63e8004bf60416df3a62b72095206f5d) 和 [BeefChan / WELearnHelper-BeefChan v1.3.4](https://github.com/BeefChan/WELearnHelper-BeefChan/tree/9c6bdd556a6a7e3a956135fa164fa9543d3ea63b) 为独立 GPL-3.0 扩展。见 we-LICENSE 和 weplus-LICENSE。本次发行页提供对应标签源码压缩包。Studio 负责加载、切换和网页交互。
- [enncy / OCS 网课助手](https://github.com/ocsjs/ocsjs) 5.10.7 用于学习通及智慧树网页，包含 Studio 的 WebView2 适配层。MIT，见 OCS-LICENSE.txt。
- [perhaps-yo / zhihuishu](https://github.com/perhaps-yo/zhihuishu) 为智慧树网页功能的参考来源。MIT，见 ZHS-LICENSE.txt。

## 其他关联项目

- [YCCDSZXH / welearn](https://github.com/YCCDSZXH/welearn) 和 [GDUTMeow / WelearnBrainBurst](https://github.com/GDUTMeow/WelearnBrainBurst) 对应市场中的 WE Learn 适配入口。Studio 使用自己的网页交互和本地模型流程，功能与原仓库有差异。
- [Avenshy / WELearnToSleep](https://github.com/Avenshy/WELearnToSleep) 已归档，仅列为参考。
- [jhl337 / Auto_WeLearn](https://github.com/jhl337/Auto_WeLearn) 提供独立桌面程序。社区版安装包随附原作者 GitHub Releases 中未经修改的 WeLearn.Helper.exe。原作者声明仅供学习参考，永久免费，禁止倒卖及代刷牟利。已核对 [v1.0b](https://github.com/jhl337/Auto_WeLearn/releases/tag/v1.0b)，大小为 32,061,859 字节，SHA-256 为 d35b6d260cc56b3a9ae406311cb8946ffb437caeaff89f4ba05c1e72672cc11b。其他正式版须提供 GitHub 发布文件摘要。

## 运行与构建组件

- 本地推理使用 [llama.cpp](https://github.com/ggml-org/llama.cpp) 和按需下载的 [Qwen2.5-1.5B-Instruct GGUF](https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF)。见 llm-LICENSE-llama、llm-LICENSE-Qwen 和安装资源中的附属许可证。
- 构建工具使用 [Mono.Cecil 0.11.6](https://github.com/jbevain/cecil/tree/0.11.6) 和 [Inno Setup](https://jrsoftware.org/isinfo.php)。浏览器使用 [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)。
- 按需安装的运行环境可能涉及 [uv](https://github.com/astral-sh/uv)、[Python](https://www.python.org/)、[Microsoft Build of OpenJDK](https://www.microsoft.com/openjdk)、[Maven](https://maven.apache.org/)、[Node.js](https://nodejs.org/) 和 [ChromeDriver](https://developer.chrome.com/docs/chromedriver/)。各组件使用其各自的许可条件。

