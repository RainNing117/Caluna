# 第三方声明

Caluna 使用了以下第三方组件与数据。各组件的版权归其作者所有。

## 1. iNKORE.UI.WPF / iNKORE.UI.WPF.Modern

- 用途：WPF 上的 Fluent Design（WinUI 风格）控件与主题资源。
- 版本：iNKORE.UI.WPF 1.2.8、iNKORE.UI.WPF.Modern 0.11.0（NuGet 分发）。
- 许可证：MIT License，Copyright (c) iNKORE Studios。
- 项目地址：<https://github.com/iNKORE-NET/UI.WPF.Modern>

## 2. chinese-days 节假日数据

- 用途：中国大陆法定节假日与调休补班数据（2004–2027）。
- 来源：<https://github.com/vsme/chinese-days>（`chinese-days.json`）。
- 许可证：MIT License。
- 说明：数据以嵌入资源形式随 `Caluna.Core` 程序集分发，仅用于日历中“休 / 班”角标与节假日名称展示。

## 3. 小米天气公开接口

- 用途：天气实况、逐小时与逐日预报数据（`weatherapi.market.xiaomi.com`）。
- 说明：Caluna 通过该接口的公开请求参数访问数据，不包含小米的任何私有代码或数据文件。接口数据版权归小米科技有限责任公司所有。若接口策略调整，天气模块会显示错误提示并回退到本地缓存。
- 该接口为第三方公开服务，仅用于个人学习与自用场景。

## 4. 农历数据

- 农历换算采用 1900–2100 年农历年编码表，数据来源于公开的农历算法资料，并与 .NET `System.Globalization.ChineseLunisolarCalendar` 逐年交叉校验。

## 5. .NET 与 WPF

- 运行时与桌面框架：.NET 10（MIT License，Copyright (c) .NET Foundation and Contributors）。
