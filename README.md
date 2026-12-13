# 文件打开记录

教室一体机（Windows + Android 双系统触摸屏）上用的文件访问留痕工具。托盘常驻，静默记录这台机器上被打开过的文件，提供一个类似资源管理器的界面给管理员查看。

## 它做什么

- **记录打开过的文件**：来源是 Windows 自己的「最近使用」快捷方式和各程序的跳转列表，不注入、不挂钩子、不改任何程序
- **U 盘留档**：U 盘里被打开过的文件留一份副本，盘拔了也能双击打开、也能看预览；插回来时自动校验并更新，不会越存越多份
- **实时**：监听「最近使用」文件夹，文件关闭后 1~2 秒内出现在列表里
- **一体机友好**：全自绘界面，触屏整行可点、可拖动滚动、按钮按手指尺寸做

## 下载

安装包在 [Releases](https://github.com/zhangzm0/file-open-tracker/releases)，免安装运行时只要一个 exe。

## 界面

![主界面](ui0.png)

![设置](ui1.png)

## 排序

默认「按热度」：每打开一次记 1 分，权重每 7 天折半，热度和累计次数分开显示。

    S(p) = Σ 2^(-Δt/7)      Δt = 距今天数

也可以按时间 / 名称 / 路径排，点表头也行。

## 数据放在哪

| 路径 | 内容 |
|---|---|
| `%LOCALAPPDATA%\FileOpenTracker\config.ini` | 配置 |
| `D:\打开记录\打开记录.csv` | 打开记录（时间、文件名、完整路径、来源、创建时间） |
| `D:\打开记录\U盘记录.csv` | U 盘接入历史 |
| `D:\打开记录\U盘明细.csv` | U 盘文件清单 |
| `D:\打开记录\U盘留档\打开即存档\` | 被打开过的 U 盘文件的副本 + `索引.tsv` |

没有 D 盘时记录目录回落到「文档\打开记录」。

## 构建

不需要 .NET SDK，用系统自带的编译器就行：

```bat
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /target:winexe /platform:anycpu /optimize+ ^
  /win32icon:app.ico /resource:app.ico,FileOpenTracker.app.ico ^
  /out:文件打开记录.exe ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  src\fl\Part1.cs src\fl\Part2.cs src\fl\Part3.cs
```

安装包用 Inno Setup 6 编译 `setup.iss`。

## 已知边界

- 数据源只认「最近使用」和跳转列表，**不写这些记录的程序（部分便携版、直接双击 exe 读文件的工具）抓不到**
- Windows 是在文件**关闭时**才写「最近使用」的，正在打开的文件扫不到
- 记录按 Windows 账户隔离，多账户机器要各自安装
- 这是留痕工具，不是防作弊工具：它能被任务管理器结束、能被设置里的开关关掉

## 许可

MIT。用不用、改不改、装不装到自己的机器上都随意。

## 使用前

涉及记录他人文件访问和留存副本，请在告知书/上机守则里写清楚，并约定保留期限。
