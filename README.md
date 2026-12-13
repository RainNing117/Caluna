# Caluna · 日历与天气

>[!CAUTION]
>本项目包括Readme.md完全由DeepSeek v4.1 Flash开发。仓库所有者仅负责测试Bug和指导AI编程。如您不信赖AI编程，请考虑使用其他软件。

Caluna 是一个 Windows 11 风格的桌面日历应用，把公历、农历、节假日与实时天气放在同一个界面里。界面基于 WPF 与 iNKORE UI（Fluent/WinUI 外观），日历、农历、节假日与天气解析全部由本地代码实现，默认使用 Mica 标题栏与圆角卡片。

![月视图](docs/preview.png)

| 年视图 | 日视图 | 天气页 | 设置页 |
| --- | --- | --- | --- |
| ![年视图](docs/preview-year.png) | ![日视图](docs/preview-day.png) | ![天气页](docs/preview-weather.png) | ![设置页](docs/preview-settings.png) |

## 功能

**界面**

- 左侧 iNKORE NavigationView 导航，`月 / 年 / 日` 视图切换使用 WinUI 风格的 Pivot 分段控件 + DrillIn 页面过渡。
- 所有内容卡片统一使用 iNKORE UI 的 Fluent 卡片画刷（`CardBackgroundFillColorDefaultBrush` / `CardStrokeColorDefaultBrush`），随浅色/深色主题自动切换。

**日历**

- 月视图：固定 6 行 × 7 列的月网格，显示公历日期、农历日期、节日/节气名称，周末着色，今天高亮，法定节假日显示“休”角标、调休补班显示“班”角标。
- 年视图：一年 12 个迷你月，当前月以强调色描边，点击任意月份切换到该月的月视图。
- 日视图：当天的公历、农历、干支与生肖，以及当天的天气概况（天气文字、当前温度、体感、最高/最低温、日出日落）与逐小时时间轴；接口覆盖今天与明天，选择这两天时会直接展示对应日期的逐小时数据。
- 交互：`今天` 回到今天，左右箭头与鼠标滚轮切换月份（滚动做了节流），单击日期进入日视图，顶部 Pivot 分段控件（`月 / 年 / 日`）切换视图，切换时播放 WinUI DrillIn 过渡（进入页自下而上 44px 淡入、离开页淡出），Pivot 指示条随选中项滑动。
- 农历：1900–2100 年农历年编码表换算，并与 .NET `ChineseLunisolarCalendar` 逐年交叉校验；支持闰月、节气名称与生肖。
- 节假日：内置 chinese-days 2004–2027 年数据（嵌入资源），用于“休 / 班”角标与节日名称。

**天气**

- 当前实况：城市、更新时间、天气文字、温度、体感温度、今日高低温、空气质量（AQI 进度条与等级文案）。
- 逐小时：接口返回的今天剩余时段与明天逐小时数据（约 24 条），横向滚动。
- 未来 7 天：日期、星期、天气文字、最高/最低温、风力、AQI。
- 天气详情：湿度、风向风力、气压、空气质量、日出日落。
- 数据来自小米天气公开接口；请求失败时回退到上一次成功缓存，并在界面上标注“缓存”与缓存时间。
- 支持“使用当前位置”（Windows 定位）与手动选择城市。

**设置**

- 外观：主题（跟随系统 / 浅色 / 深色，切换立即生效）、强调色（跟随系统 / 自选颜色…，支持色轮取色与十六进制输入）。
- 日历：每周起始日（周一 / 周日）、显示农历。
- 天气：温度单位（°C / °F）、自动刷新间隔（15 / 30 / 60 分钟或不自动刷新）、城市搜索、自定义经纬度、恢复默认设置。
- 所有设置即时生效并持久化到 `%LOCALAPPDATA%\Caluna\settings.json`。

## 技术栈

| 部分 | 说明 |
| --- | --- |
| 运行时 | .NET 10（WPF，`net10.0-windows10.0.18362.0`） |
| 界面 | WPF + [iNKORE.UI.WPF.Modern](https://github.com/iNKORE-NET/UI.WPF.Modern) 0.11.0 / iNKORE.UI.WPF 1.2.8（导航、设置卡片、InfoBar、对话框、Fluent 卡片画刷） |
| MVVM | CommunityToolkit.Mvvm 8.2.1 |
| 依赖注入 | Microsoft.Extensions.DependencyInjection 10.0.0 |
| 核心库 | `Caluna.Core`：纯 .NET 类库，负责日历、农历、节假日、天气解析、缓存与设置，不依赖任何 UI 类型 |

## 构建与运行

需要 Windows 10 版本 1809 及以上与 .NET 10 SDK。

```powershell
dotnet build Caluna.slnx -c Debug
dotnet run --project Caluna/Caluna.Desktop.csproj
```

运行测试（自检程序，覆盖农历与 BCL 交叉校验、节假日、天气解析、缓存与设置持久化）：

```powershell
dotnet run --project Caluna.Tests/Caluna.Tests.csproj
```

> 在受限或沙箱环境中运行测试时，请把 `TMP`/`TEMP` 指向项目内的可写目录（测试会在临时目录中创建缓存与设置文件），例如：`$env:TEMP="$PWD\.test-tmp"`。

### 在远程桌面或虚拟机上运行

部分远程桌面/虚拟机会话没有可用的 D3D 加速，WPF 窗口可能只出现背景而内容不绘制。此时用软件渲染启动：

```powershell
$env:CALUNARENDER = 'software'
dotnet run --project Caluna/Caluna.Desktop.csproj
```

## 目录结构

```
Caluna.slnx                 解决方案
Directory.Build.props       公共编译属性
NuGet.config                包源配置
Caluna.Core/                核心库（无 UI 依赖）
  Calendar/                 农历换算、节气、月/日模型
  Data/                     chinese-days 节假日数据读取
  Infrastructure/           日志、路径
  Models/                   日期、天气、设置等模型
  Settings/                 设置读写与规范化
  Weather/                  小米天气客户端、解析（天气代码转中文）、缓存、城市搜索
Caluna/                     桌面应用（WPF）
  Services/                 定位与对话框服务
  Styles/                   公共样式与控件模板
  Theming/                  调色板与主题服务
  ViewModels/               日历、天气、设置、城市搜索、主窗口视图模型
  Views/                    月/年/日视图、天气页、设置页
  Converters/               值转换器
Caluna.Tests/               自检控制台程序
```

## 数据与文件位置

- 设置：`%LOCALAPPDATA%\Caluna\settings.json`
- 天气缓存：`%LOCALAPPDATA%\Caluna\cache\weather-*.json`
- 崩溃日志：`%LOCALAPPDATA%\Caluna\logs\crash.log`

天气请求会把所选城市的坐标或城市标识发送到小米天气接口，除此之外不发送任何用户数据，也不做任何遥测。

## 第三方组件与数据

iNKORE UI 组件、chinese-days 节假日数据、小米天气接口与农历算法来源见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
