# 一拍即合 · Unity 单打原型

## 先试玩

解压后双击同级 rally 文件夹中的 index.html，即可在桌面浏览器运行网页版。网页与 Unity 分别实现，共用角色造型。网页不需要安装 Unity。

## 在本机打开 Unity 工程

1. 从 https://unity.com/download 安装 Unity Hub。Windows 用户也可以运行工程目录下的 InstallHub.cmd，通过系统 winget 安装官方 Hub。
2. 在 Hub 中登录自己的 Unity ID，按自己的使用资格启用许可。在 Installs 安装 Unity 6.7 LTS 最新修补版。无需手机构建模块。
3. 选择 Projects → Add → Add project from disk，选中本 README 所在的 UnityRally 目录。工程以 6000.3.0f1 为版本基线，Hub 如提示版本不同，选择已安装的 6000.7 LTS 修补版。请保留 Built-in Render Pipeline。
4. 打开 Assets/Scenes/Court.unity，按 Play。场地由 RallyGame.Boot 在运行时创建，编辑模式的场景只有占位对象。角色选择左右切换，按“穿这套上场”。推荐横屏 16:9。若按键无反应，检查 Player Settings 的 Active Input Handling 为 Input Manager (Old) 或 Both，并聚焦 Game 视图。中文显示依赖系统中文字体。
5. 如需生成桌面程序，在 File → Build Profiles 的 Scene List 中加入 Court.unity，选本机桌面平台后 Build And Run。首次导入时 Unity 自动创建缺省项目设置和资源元数据。

## 玩法

- 空格或下方按钮发球、启动对方发球或挥拍。角色自动跑位。等按钮变绿再挥拍。V 切换轴测和底线镜头，Esc 暂停。选择运动或难度会开始新比赛。
- 网球三盘两胜，每盘 6 平抢七。匹克球采用发球方得分制，11 分且领先两分获胜。单打使用比赛计分。双打练习由岸边浪千叠守右侧，zxaura 自动接左侧来球，对手为 saxon 和小李飞刀。练习记录连续回球数，由用户发球，切换模式会重新开始。头顶 ID 为白字，己方金色勾边、对方灰色勾边，无底框。轨迹和失误为模拟，双方均落地后触球。没有主动截击、正式双打计分、联机、蓝牙手环或完整赛事裁判。
- 3D 球场搭配面向镜头的分层 2D 角色。16 种动物与 12 套星座球衣独立切换。设置使用 PlayerPrefs 保存，网页版有独立的存档。

## 核验范围

- Assets/Scripts/Match.cs 为独立比赛模块。Tests/Check.cs 可在 Unity 外与 Match.cs 一起编译为 .NET 控制台程序，覆盖计分与 16 场模拟比赛和 8 组双打练习。
- 两个运行脚本已用 .NET 8 Roslyn 和 UnityEngine.Modules 2021.3.33 参考程序集检查编译。Unity 6 编辑器导入、渲染、着色器、输入及平台构建还需真机验证。
- Assets/Resources/*.bytes 是已包含的 PNG 图集。需要更新原画时，保留同级 rally 目录，安装 Python Playwright 和 Chromium 后运行 python Tools/atlas.py。游戏运行本身无需 Python。

## 横屏与转播界面

- 更新旧工程时，退出播放，替换 Assets/Scripts 下的 Match.cs、RallyGame.cs，将 Assets/Resources/Audio 整个目录放到对应位置。保留本机 .meta 和项目设置。
- 手机默认底线镜头。横屏时点球场空白处或右下角发球、接发准备和挥拍。角色自动追球，击球后回位，练习搭档按来球深浅前后补位。网页版竖屏时暂停对局，转回横屏恢复。
- 左上角圆点标出发球人，左右区按发球人朝向判断。局内按我方在前、对方在后读比分。网球 AD 表示占先。结算卡约停留 2.35 秒，可以点下一球跳过。双打练习只统计回球和最佳纪录。
- Unity 暂停菜单提供音乐和音效开关。网页右上角喇叭控制音效，暂停菜单控制音乐。音频由 Tools/music.py 合成，开发者可用 Python、NumPy 和 ffmpeg 重新生成资源并嵌入网页。运行时不需要安装这些工具。
- 在 Unity 的 Game 窗口可以用 844 × 390 模拟横屏布局。发布到手机需要另装对应平台 Build Support，iOS 还需要 Xcode 和签名。请将 Player Settings 的屏幕方向设为 Auto Rotation，仅允许 Landscape Left 和 Landscape Right，以适配启动画面。

## 场地与人物比例

Unity 每个世界单位为 1 米。网球场长 23.77 米，单打宽 8.23 米，双打宽 10.97 米。匹克球场为 13.41 × 6.10 米。人物站立高度统一为 1.70 米，从鞋底量至头顶，包含耳朵，排除阴影、球拍和 ID。前后景按镜头投影自然缩放。更换角色图集后须同步核对两版的头顶行号与鞋底锚点。
