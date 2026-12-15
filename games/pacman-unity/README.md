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
4. 在与 `unitygames` 同级的 `psyspec` 目录安装 requirements.txt 后运行 `python check.py "会话目录" --rules ../unitygames/games/pacman-unity/telemetry/marker_config.json`。微秒时间戳表示软件观测时刻。游戏未启用真实设备打标。

每局一个 block，每个礁区一个 episode。以 60 Hz 记录每步实际采用的转向和声呐指令，以及更新后的游戏状态。输入映射 `helm/1` 的空数组表示无新指令。单个整数的低三位为 0 无转向、1 右、2 下、3 左、4 上，位值 8 表示声呐。状态 `pearl-drift/1` 使用每格 60 单位的整数坐标，从左上角开始向右、向下递增。暂停、视角切换、碰撞和收集分别记录。回放核验范围为游戏逻辑，镜头、粒子和声音不参与逐步比较。

## PsyBridge 与 OBS

本版使用 PsyUnity 0.2.0。F1 开启 **RECORD** 后可独立选择下面两项，默认都关闭。关闭 RECORD 会同时清除两项选择。启用前确认参与者同意相应的采集内容。选项会保留到手动关闭或退出程序。

| MOCK | OBS | 本局输出 |
|---|---|---|
| 关 | 关 | 仅本地行为和回放，无需 Bridge |
| 开 | 关 | 增加模拟标记、驱动回执和时钟观测 |
| 关 | 开 | 增加游戏窗口录像与时钟观测，驱动为 `none`，不请求标记 |
| 开 | 开 | 同时记录行为、模拟标记和录像 |

1. 启动支持 Unity 的 [PsyBridge Desktop](https://github.com/psygames-lab/psybridge) 或使用随游戏分发的命令行版。没有 Desktop 时游戏会按需启动私有服务。旧桌面端仍可用于 Mock，录像会改用随游戏提供的新版服务。
2. 录像使用 Windows 独立游戏窗口，保持可见且标题唯一。启用 OBS WebSocket，退出工作室模式、停止其他输出，静音全局麦克风和桌面音频。只请求采集游戏窗口及应用声音。编辑器内无法录像。
3. 点 DONE、按 Enter，连接就绪后开始。连接期间可按 Esc 取消。按 F2 结束或正常通关，等待 SAVING 完成再退出。结算页点 FOLDER。中断的会话不可当作完整数据使用，重试需另开一局。

同一会话目录下的 `bridge.json` 给出结果与录像文件名 `<session_id>_gameplay.*`。Mock 的 `marker_requests.jsonl` 和 `markers.jsonl` 可与[事件表](telemetry/marker_config.json)交叉核对。两端在开始、结束及每五秒进行一次对时，保存在 `clock_pairs.jsonl`。白色方块提示首尾同步事件 241 和 242。游戏暂停时录像继续。回放只模拟游戏逻辑，不重新触发打标或录像。

## Unity 工程

把 `unitygames` 和 `psyunity` 并排放置。Unity 6000.7.0f1 将从 `file:../../../../psyunity` 加载本地 SDK。用 Unity Hub 添加 `unitygames/games/pacman-unity`。打开 `Assets/Scenes/SampleScene.unity` 后按 Play，运行时由 `PearlDrift.Boot` 创建游戏。项目包含官方 Unity Pipeline 1.1.0，供编辑器连接 MCP。

在项目目录用 PowerShell 运行以下命令。保留图形设备以编译 URP 景深变体。

```powershell
$editor = (unity editors --installed --json | ConvertFrom-Json).data.items | Where-Object version -eq '6000.7.0f1' | Select-Object -First 1 -ExpandProperty location
& $editor -batchmode -force-d3d11 -quit -projectPath "$PWD" -executeMethod ReefBuild.Windows -logFile "$PWD\build.log"
```

发行版输出到 `Build/Windows`。如需随包提供 Bridge，在同级 `psybridge` 仓库按说明运行 `python build_windows.py`，将整个 `dist/PsyBridge` 文件夹复制到 `PearlDrift.exe` 旁，确保 `PsyBridge/PsyBridge.exe` 和 `PsyBridge/_internal` 均存在。OBS 由使用者在本机提供。仅使用新版 Desktop 时可以省略复制步骤。

### 联调

构建命令额外传入 `-reefSmoke` 会先运行 `ReefChecks.Verify`，检查三次响应、中断、拒绝录制编辑器、碰撞、声呐、双关通关和回放。记录在 `Build/Checks` 下。随后在 `Build/QA` 生成测试播放器。同样将 PsyBridge 文件夹放在测试播放器旁，或使用新版 Desktop。

在项目目录运行 `python verify.py` 检查本地、Mock 和提前退出。运行 `python verify.py --obs` 会另外开启两次真实 OBS 录像，需安装 FFmpeg、ffprobe 和 PsySpec 依赖。保持游戏窗口可见。每次测试使用独立的 `Build` 子目录，保存 QA 数据、日志与截图。发行版不含自动输入或截图脚本。
