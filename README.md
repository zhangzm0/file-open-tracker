# 文件打开记录

Windows 上的文件打开记录小工具。装上就不用管——打开过的文件自动记下来，想查的时候点一下托盘图标就能看。

## 它做什么

- **记录打开过的文件**：数据来自 Windows 自己的「最近使用」和程序自带的跳转列表，不注入进程、不挂钩子、不改任何程序的行为
- **U 盘文件也有副本**：U 盘里被打开过的文件留一份，盘拔了也能双击打开、也能看预览；插回来时自动校验更新，不会越存越多份
- **实时**：监听「最近使用」文件夹，文件关闭后 1~2 秒内出现在列表里
- **触屏能用**：全自绘界面，整行可点、可拖动滚动、按钮按手指尺寸做

## 下载

[Releases](https://github.com/zhangzm0/file-open-tracker/releases) 里两个文件，挑一个用：

- `FileOpenTracker_Setup_v1.0.1.exe` — 安装版，装完自动开机自启，托盘图标点一下就能打开
- `FileOpenTracker_Portable_v1.0.1.exe` — 绿色版，改名随便放，双击就跑，不用安装

两个版本记录的东西完全一样，配置都写在 `%LOCALAPPDATA%\FileOpenTracker`，记录落在「打开记录」目录。

## 界面

[![主界面](https://cdn.jsdelivr.net/gh/zhangzm0/file-open-tracker@master/ui0.png)](https://cdn.jsdelivr.net/gh/zhangzm0/file-open-tracker@master/ui0.png)

[![设置](https://cdn.jsdelivr.net/gh/zhangzm0/file-open-tracker@master/ui1.png)](https://cdn.jsdelivr.net/gh/zhangzm0/file-open-tracker@master/ui1.png)

## 排序

默认按「热度」：每打开一次记 1 分，权重每 7 天折半，热度和累计次数分开显示。

    S(p) = Σ 2^(-Δt/7)      Δt = 距今天数

也可以按时间 / 名称 / 路径排，点表头也行。

## 数据放在哪

| 路径 | 内容 |
| --- | --- |
| %LOCALAPPDATA%\FileOpenTracker\config.ini | 配置 |
| D:\打开记录\打开记录.csv | 打开记录（时间、文件名、完整路径、来源、创建时间） |
| D:\打开记录\U盘记录.csv | U 盘接入历史 |
| D:\打开记录\U盘明细.csv | U 盘文件清单 |
| D:\打开记录\U盘留档\打开即存档\ | 被打开过的 U 盘文件的副本和索引 |

没有 D 盘时记录目录回落到「文档\打开记录」。

## 构建

不需要 .NET SDK，用系统自带的编译器就行：

```bat
"C:WindowsMicrosoft.NETFramework644.0.30319csc.exe" /codepage:65001 /target:winexe /platform:anycpu /optimize+ ^
  /win32icon:app.ico /resource:app.ico,FileOpenTracker.app.ico ^
  /out:文件打开记录.exe ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  srclPart1.cs srclPart2.cs srclPart3.cs
```

安装包用 Inno Setup 6 编译 `setup.iss`。

## 已知边界

- 数据源只认「最近使用」和跳转列表，不写这些记录的程序（部分便携版、直接双击 exe 读文件的工具）抓不到
- Windows 是在文件**关闭时**才写「最近使用」的，正在打开的文件扫不到
- 记录按 Windows 账户隔离，多账户的机器要各自安装
- 能被任务管理器结束，能被设置里的开关关掉——它是记录工具，不是防篡改工具

## 许可

MIT。用不用、改不改、装不装到自己的机器上都随意。

## 使用前

多人共用的机器上，最好事先说一声这台机器会记录打开过的文件；如果开了 U 盘留档，记得约定这些副本保留多久。
