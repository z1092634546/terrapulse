# 一拍即合 · Unity 6.7 三维比赛版

## 在现有工程里调画面

打开 **Tools → 一拍即合 → 画面调节 → 预览双打**。Unity 会加载 Court 场景，进入 Play，停在网球双打的发球前。调整时看 **Game** 视图。点击「开始比赛」或按空格开始，Esc 返回大厅。已在对局中打开调节面板时会保留当前比赛。

- **恢复复古预设** 会选中 2.5D 纸上球场，使用网页版的青绿球场、陶土外沿、奶油纸色与网点。预设以 0 EV 显示原色。仍偏亮可试 −0.3 EV，偏暗时向右调。
- **明暗层次** 控制角色和道具的阴影深浅。**描边粗细** 和 **印刷纹理** 控制墨线、颗粒与网点。只调节比赛场景，比分和操作按钮保持原色。
- **底线** 可查看完整公园。比赛中按 V 切换视角。手机上可用「暂停 → 画面调节 → 保存并继续」。设置保存在当前设备的 PlayerPrefs 中，退出 Play 后保留。编辑器设置不会自动传到其他设备。

## 如果菜单还没有出现

**之前解压过 RallyUnity3D 的玩家**可以保留原工程。停止 Play，在 Unity 中用 **Assets → Import Package → Custom Package** 导入 [RallySync.unitypackage](https://raw.githubusercontent.com/z1092634546/terrapulse/rally-unity-3d/Tools/RallySync.unitypackage)，保留两个文件的勾选。等待编译后点击 **Tools → 一拍即合 → 同步更新**，查看清单后点「应用更新」。首次画面升级随工具提供，可离线应用。若之后已有新版，再点一次同步即可检查。

**已用 Git 克隆的玩家**在 GitHub Desktop 选中 `rally-unity-3d`，首次用 **Pull origin**。也可以在该分支的仓库目录运行 `git pull --ff-only origin rally-unity-3d`。回到 Unity 等待编译，之后可用同一个同步菜单。

## 后续同步

每次停止 Play 后可点 **Tools → 一拍即合 → 同步更新**。工具只在点击时检查本分支，列出改动供确认。Unity 会编译和运行新代码，请先核对来源。工具无需常驻服务，不接收远程操作，也不上传工程。

- **解压版**只同步游戏脚本、画面面板和着色器，不会删除文件或更换 FBX、场景、存档、同步工具及已有的 .meta。首次离线升级后通过 GitHub 公共接口读取版本并核对文件。原文件备份在 `UserSettings/RallyBackups`。改过的同名文件会阻止覆盖。更新模型、场景或工具本身时需要单独处理。
- **Git 版**核对仓库、分支与已跟踪文件的改动，仅在确认后进行快进合并。遇到本地改动或分叉，请先在 GitHub Desktop 检查，不会强制重置项目。

## 新建本地工作副本

1. 通过 GitHub Desktop 克隆本仓库并切到 `rally-unity-3d`，或使用 [完整工程 ZIP](https://github.com/z1092634546/terrapulse/archive/refs/heads/rally-unity-3d.zip)。
2. 在 Unity Hub 中选择「添加 → 从磁盘添加项目」，选中包含 Assets、Packages、ProjectSettings 的 **RallyUnity3D**。使用 **Unity 6000.7.0f1** 打开，等待模型导入和编译。
3. 双击 **Assets → Scenes → Court**，按 ▶ Play。空格挥拍，V 切换视角，双人同屏时第 2 位玩家按 F。球场和 16 个动物由代码在游戏运行时加载。

[操作说明](RallyUnity3D/打开说明.txt) · [单独摆放角色和场地](https://github.com/z1092634546/terrapulse/tree/rally-models-fbx)

已使用 Unity 参考程序集检查编译，测试了比赛逻辑，并用 FBX 和着色器离线检查了球场。尚未在 Unity 编辑器、Metal 和手机实机中验证。
