# Pearl Drift · 深海拾光

PsyGames Lab 的 Unity 迷宫追逐游戏。驾驶小潜艇在两片珊瑚礁中收集珍珠和海星，躲开章鱼、鳐鱼和螃蟹。角色、礁石、光效和音效均由项目内代码生成。

## 直接游玩

解压 Windows x64 发行包，保留整个目录。打开 `PearlDrift.exe`，按 Enter 开始，首次转向后追兵开始游动。无需安装 Unity、MCP 或设备服务。

| 操作 | 键盘 | 手柄 |
| --- | --- | --- |
| 开始、进入下一区 | Enter | A |
| 转向，提前指定下一处可行的转弯 | WASD 或方向键 | 左摇杆或方向键 |
| 发射声呐 | E | A |
| 全景与跟随镜头切换 | C | Y |
| 暂停、恢复 | 空格 | Start |
| 本局结算 | F2 | 暂停后点 END |
| 静音、恢复音效 | M | |
| 返回主页、主页退出 | Esc | B |

每颗珍珠得 10 分。海星得 100 分，提供 6 秒护盾，期间珍珠得分翻倍，反击追兵得 200 分。声呐能定住半径 5 格内的追兵约 2.4 秒，冷却 8 秒。撞上活动追兵会消耗一条命，已经收集的珍珠会保留。两片礁区共享三条命。

## 本地行为记录

1. 默认自由游玩。经参与者同意后，按 F1 或点 STUDY，使用代号并点 RECORD OFF 将开关切到 ON。点 DONE，回到主页再开始。
2. F2 或正常胜负结算会关闭记录。点 FOLDER 查看会话。默认根目录为 `%USERPROFILE%\AppData\LocalLow\PsyGames Lab\Pearl Drift\Sessions`。关闭游戏打断采集会留下不完整记录。
3. 结算页按 R，以独立模型逐步核对本局并播放。空格暂停，左右跳转一秒，Esc 返回。保留原始清单及 JSONL 以供离线分析。游戏内回放入口仅针对当前结算的会话。
4. 在与 `unitygames` 同级的 `psyspec` 目录安装 requirements.txt 后运行 `python check.py "会话目录"`。微秒时间戳表示软件观测时刻。未接入硬件同步、设备打标或 OBS。

每局一个 block，每个礁区一个 episode。以 60 Hz 记录每步实际采用的转向和声呐指令，以及更新后的游戏状态。输入映射 `helm/1` 的空数组表示无新指令。单个整数的低三位为 0 无转向、1 右、2 下、3 左、4 上，位值 8 表示声呐。状态 `pearl-drift/1` 使用每格 60 单位的整数坐标，从左上角开始向右、向下递增。暂停、视角切换、碰撞和收集分别记录。回放核验范围为游戏逻辑，镜头、粒子和声音不参与逐步比较。

## Unity 工程

把 `unitygames` 和 `psyunity` 并排放置。Unity 6000.7.0f1 将从 `file:../../../../psyunity` 加载本地 SDK。用 Unity Hub 添加 `unitygames/games/pacman-unity`。打开 `Assets/Scenes/SampleScene.unity` 后按 Play，运行时由 `PearlDrift.Boot` 创建游戏。项目包含官方 Unity Pipeline 1.1.0，供编辑器连接 MCP。

在项目目录用 PowerShell 运行以下命令。保留图形设备以编译 URP 景深变体。

```powershell
$editor = (unity editors --installed --json | ConvertFrom-Json).data.items | Where-Object version -eq '6000.7.0f1' | Select-Object -First 1 -ExpandProperty location
& $editor -batchmode -force-d3d11 -quit -projectPath "$PWD" -executeMethod ReefBuild.Windows -logFile "$PWD\build.log"
```

发行版输出到 `Build/Windows`。额外传入 `-reefSmoke` 会先运行 `ReefChecks.Verify`，检查三次响应、中断、碰撞、声呐、双关通关和回放校验，并在 `Build/QA` 生成仅用于测试的播放器。测试记录在 `Build/Checks` 下。启动测试播放器前设置环境变量 `REEF_OUTPUT` 为现有的空目录绝对路径，保持游戏窗口可见。它会用虚拟键盘操作游戏，保存各阶段截图，将本局目录写入 `session.txt`，随后自动退出。设置 `REEF_FILM=1` 则改为录制无采集的演示帧。发行版不含自动输入或截图脚本。
