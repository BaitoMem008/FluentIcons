# Fluent Icons 0.8.6

用于浏览、匹配和批量更换 Windows 快捷方式图标，支持备份撤销、离线超分和可选的 AI 重绘。

## 环境

Windows x64，使用 .NET Framework 4.8 的 C# 编译器和 WPF 程序集。无需 NuGet 还原。

## 编译

克隆仓库或解压后在本目录打开 PowerShell，运行以下命令。

```powershell
.\build.ps1
.\FluentIcons.exe
```

发布时将 Icons 文件夹与生成的 FluentIcons.exe 放在同一目录。可运行 .\FluentIcons.exe --test 执行内置自测，结果保存在 work/test-result.txt。

## 文件说明

Studio.cs 为入口与主界面。Engine.cs、Design.cs、Render.cs 和 GameSR.cs 负责图标读取、预览、取景和超分。AI.cs、ApiSettings.cs 负责重绘及服务设置。Sync.cs、Public.cs、Store.cs 和 Special.cs 处理同步及特殊入口。

assets 里是三张匹配样本，GameArt.png 是对应高清稿，编译时嵌入程序。Icons 内含 1,019 个运行时图标。使用与配色说明见 [使用说明](Guide.txt) 和 [重绘指南](Fluent-Redraw-Guide.md)。

本包不含用户配置和 API 密钥。第三方标志和游戏素材的再分发权需单独核实。

## 修改 AI 绘图要求

在 Design 目录编辑 Common.md（通用几何与小尺寸要求）、Software.md（软件重绘与柔和配色）或 Game.md（游戏原画修复），保存为 UTF-8 后重新运行 build.ps1。三份模板会嵌入程序，发布时无需另带 Design 目录。

手动重绘可以在发送前编辑提示词。自动游戏修复按原图的取景方式追加裁切要求，修改模板会更新缓存键，下一次在线生成可能再次计费。接口只收到组合后的提示词和请求中所选的图片，不会读取整个仓库。配色与圆度提示不代替导出后的几何校验。
