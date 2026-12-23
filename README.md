# AC8 Mouse Flight · 皇牌空战 8 鼠标飞控

用鼠标直接操纵《皇牌空战 8》的俯仰和滚转。左手控制油门和偏航，右手微调机头。追着目标转大弯时，按住空格就能持续拉杆，不用反复抬鼠标。

**[下载 Windows x64 便携版](https://github.com/Fat1aoGod/AC8-Mouse-Flight/releases/latest/download/AC8-Mouse-Flight-win-x64.zip)**　·　[版本记录和 SHA-256](https://github.com/Fat1aoGod/AC8-Mouse-Flight/releases)　·　[English quick start](#english-quick-start)

![AC8 鼠标飞控的输入预览、灵敏度、上下反转和键盘布局](docs/preview.png)

## 第一次起飞

1. 下载并解压整个 ZIP，打开 `AC8MouseFlight.exe`。在左侧预览区移动鼠标，检查俯仰方向。如果习惯上推抬头，打开「上下反转」。
2. 在游戏中选择**专家操作**。进入鼠标设置，关闭**鼠标自机操作**，保留**鼠标镜头操作**。应用设置，退出菜单后等面板显示「准备就绪」。
3. 进入单人飞行，松开飞行键，让游戏处于前台，按 **F8** 接入。先在高空试飞，灵敏度从 100% 开始调。
4. 再按一次 **F8** 即可断开。Esc 或切出游戏也会断开，切回来后需要再按 F8。要恢复原操作，退出工具并重新开启游戏的鼠标自机操作。

**仅供单人模式使用。** 工具不识别当前任务、菜单或联机状态，进入菜单、过场或多人模式前请先断开。未测试多人兼容性。

## 飞行键盘布局

| 输入 | 动作 |
| --- | --- |
| 鼠标横移 | 向左或向右滚转 |
| 鼠标下拉 / 上推 | 默认抬头 / 压头，可反转 |
| W / S | 加速 / 减速 |
| A / D | 左右偏航 |
| 空格 / 左 Ctrl | 持续拉起 / 持续压头，同时按下时相互抵消 |
| 左 Shift | 与 W 一样加速 |
| ↑ ↓ / ← → | 压头、抬头 / 左滚、右滚 |
| F8 | 接入或断开 |

键盘优先控制按下的轴。比如按住空格拉起时，仍能横移鼠标控制滚转。想用游戏里的自定义键位，可以关闭面板的「飞行键盘布局」。

武器、目标选择和自由观察沿用游戏绑定。常见键位为左键机炮、右键发射当前武器、T 或中键切换目标、按住 F 自由观察。观察时的鼠标位移不会累积到松手后。

## 常见问题

- **一直显示待设置**　工具读取当前 Windows 用户目录下的 `%LOCALAPPDATA%\BANDAI NAMCO Entertainment\ACE COMBAT 8\Saved\SaveGames\System.sav`。先在游戏里保存设置。若出现按键冲突提示，检查俯仰、滚转、偏航和油门是否各有独立键盘绑定。
- **切回游戏没反应**　确保游戏在前台，松开飞行键再按 F8。如果系统不接受输入，断开并恢复原生操作。
- **滑得快却没转够**　工具以 120 Hz 计算两轴操纵量，再用短按和长按近似。极小的动作受游戏采样精度限制，最大转速仍由游戏和机型决定。持续拉升请用空格。

## 工作方式

程序只读游戏设置，面板偏好保存在程序旁的 `偏好.ini`。接入时通过 Windows Raw Input 读取鼠标位移，用临时低级键盘钩子处理飞行键，通过 SendInput 输出游戏已绑定的按键。断开时释放按键并移除钩子。无需另装驱动，不修改游戏文件或存档，不记录按键历史，不联网。

## 从源码构建

在 Windows x64 上运行 `build.cmd`，使用 .NET Framework 4.x 的 64 位 C# 编译器。生成的 `AC8MouseFlight.exe` 与 `AC8MouseFlight.ico` 放在同一目录即可运行。运行 `AC8MouseFlight.exe --preview` 可生成面板预览图。

安装 Python 3 后运行 `tests\run.cmd`，可离线验证键位冲突、输入释放和 21 组鼠标轨迹。测试无需游戏或个人存档，不加载真实按键发送模块。

## English quick start

AC8 Mouse Flight is a portable, unofficial mouse and keyboard controller for **ACE COMBAT 8: WINGS OF THEVE** on Windows x64. The panel is in Chinese.

1. [Download the ZIP](https://github.com/Fat1aoGod/AC8-Mouse-Flight/releases/latest/download/AC8-Mouse-Flight-win-x64.zip), extract it and launch `AC8MouseFlight.exe`.
2. Choose Expert controls in the game. Turn off native mouse flight, keep mouse camera control enabled, then apply the settings.
3. In a single-player flight, release the flight keys and press **F8**. Move horizontally to roll and pull back to pitch up. Use W/S for throttle, A/D for yaw, Space to pitch up and left Ctrl to pitch down.
4. F8 toggles the mapping. Esc or switching away disconnects it. Press F8 again after returning to the game. Disconnect before menus and cutscenes. Do not use in multiplayer.

## 许可

本项目是玩家制作的非官方工具，采用 [MITNC-1.0（MIT + NO CLAUDE）](LICENSE)。
