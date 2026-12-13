using System.Globalization;
using Caluna.Core.Calendar;
using Caluna.Core.Models;
using Caluna.Core.Settings;
using Caluna.Core.Weather;

namespace Caluna.Tests;

/// <summary>
/// Caluna 核心逻辑自检程序（无第三方测试框架依赖，便于离线运行）。
/// 运行方式：dotnet run --project Caluna.Tests
/// </summary>
internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        TestLunarNewYear();
        TestLunarLeapMonths();
        TestLunarAgainstBcl();
        TestGanZhiAndZodiac();
        TestHolidayData();
        TestCalendarMonth();
        TestCalendarYear();
        TestTemperatureFormatting();
        TestWeatherMapper();
        TestWeatherParser();
        TestWeatherCache();
        TestSettingsService();
        TestSettingsNormalize();
        TestCityParser();

        Console.WriteLine();
        Console.WriteLine(_failed == 0
            ? $"全部通过：{_passed} 项断言。"
            : $"失败 {_failed} 项，通过 {_passed} 项。");
        return _failed == 0 ? 0 : 1;
    }

    private static void Check(string name, bool condition, string? detail = null)
    {
        if (condition)
        {
            _passed++;
            return;
        }

        _failed++;
        Console.WriteLine($"  [失败] {name}{(detail is null ? string.Empty : " -> " + detail)}");
    }

    private static void Section(string title) => Console.WriteLine($"[{title}]");

    private static void TestLunarNewYear()
    {
        Section("农历春节");
        var lunar = new LunarCalendarService();
        var festivals = new[]
        {
            new DateOnly(1901, 2, 19), new DateOnly(1950, 2, 17), new DateOnly(1960, 1, 28),
            new DateOnly(1970, 2, 6), new DateOnly(1980, 2, 16), new DateOnly(1990, 1, 27),
            new DateOnly(2000, 2, 5), new DateOnly(2020, 1, 25), new DateOnly(2023, 1, 22),
            new DateOnly(2024, 2, 10), new DateOnly(2025, 1, 29), new DateOnly(2026, 2, 17),
            new DateOnly(2027, 2, 6), new DateOnly(2099, 1, 21),
        };

        foreach (var date in festivals)
        {
            var info = lunar.GetLunarDate(date);
            Check($"{date:yyyy-MM-dd} 为春节", info.LunarMonth == 1 && info.LunarDay == 1 && !info.IsLeapMonth,
                $"{info.MonthName}{info.DayName}");
            Check($"{date:yyyy-MM-dd} 春节显示", info.Text == "正月初一", info.Text);
        }

        var eve = lunar.GetLunarDate(new DateOnly(2025, 1, 28));
        Check("2025-01-28 为除夕", eve.LunarDay == 29 || eve.LunarDay == 30, eve.Text);
    }

    private static void TestLunarLeapMonths()
    {
        Section("闰月");
        var lunar = new LunarCalendarService();
        var cases = new[]
        {
            (new DateOnly(2020, 6, 1), 4),
            (new DateOnly(2023, 4, 1), 2),
            (new DateOnly(2025, 8, 1), 6),
            (new DateOnly(2014, 11, 1), 9),
            (new DateOnly(2017, 8, 1), 6),
        };

        foreach (var (date, month) in cases)
        {
            var info = lunar.GetLunarDate(date);
            Check($"{date:yyyy-MM-dd} 落在闰{month}月", info.IsLeapMonth && info.LunarMonth == month,
                $"{info.MonthName}({info.LunarMonth}) leap={info.IsLeapMonth}");
            Check($"{date:yyyy-MM-dd} 闰月名", info.MonthName == $"闰{ChineseMonth(month)}", info.MonthName);
        }

        var nonLeap = lunar.GetLunarDate(new DateOnly(2026, 3, 1));
        Check("2026-03-01 非闰月", !nonLeap.IsLeapMonth, nonLeap.MonthName);
    }

    private static string ChineseMonth(int month) => month switch
    {
        1 => "正月",
        2 => "二月",
        3 => "三月",
        4 => "四月",
        5 => "五月",
        6 => "六月",
        7 => "七月",
        8 => "八月",
        9 => "九月",
        10 => "十月",
        11 => "冬月",
        12 => "腊月",
        _ => $"{month}月",
    };

    private static void TestLunarAgainstBcl()
    {
        Section("与 BCL 交叉校验");
        var lunar = new LunarCalendarService();
        var bcl = new ChineseLunisolarCalendar();
        var min = bcl.MinSupportedDateTime.Date;
        var max = bcl.MaxSupportedDateTime.Date;
        var start = DateOnly.FromDateTime(min);
        var end = DateOnly.FromDateTime(max);
        var checkedYears = new HashSet<int>();
        var checkedLeaps = 0;
        var mismatches = 0;

        for (var date = start; date <= end; date = date.AddDays(1))
        {
            var info = lunar.GetLunarDate(date);
            var bclDate = date.ToDateTime(TimeOnly.MinValue);
            var bclYear = bcl.GetYear(bclDate);
            if (bclYear != info.LunarYear)
            {
                if (mismatches++ < 5)
                {
                    Console.WriteLine($"    年份不一致 {date:yyyy-MM-dd}: BCL={bclYear} 本地={info.LunarYear}");
                }

                continue;
            }

            if (info.LunarMonth == 1 && info.LunarDay == 1 && !info.IsLeapMonth)
            {
                checkedYears.Add(info.LunarYear);
                if (bcl.GetMonth(bclDate) != 1 || bcl.GetDayOfMonth(bclDate) != 1)
                {
                    mismatches++;
                }
            }

            if (info.IsLeapMonth && info.LunarDay == 1)
            {
                checkedLeaps++;
                if (bcl.GetLeapMonth(info.LunarYear) - 1 != info.LunarMonth)
                {
                    mismatches++;
                    Console.WriteLine($"    闰月不一致 {date:yyyy-MM-dd}: BCL={bcl.GetLeapMonth(info.LunarYear) - 1} 本地={info.LunarMonth}");
                }
            }
        }

        Check("BCL 交叉校验无差异", mismatches == 0, $"差异 {mismatches} 处");
        Check("覆盖所有年份", checkedYears.Count == 200, $"年份数 {checkedYears.Count}");
        Check("覆盖闰月", checkedLeaps >= 70, $"闰月数 {checkedLeaps}");
    }

    private static void TestGanZhiAndZodiac()
    {
        Section("干支与生肖");
        var lunar = new LunarCalendarService();
        var cases = new[]
        {
            (new DateOnly(2024, 2, 10), "甲辰", "龙", "正月初一"),
            (new DateOnly(2025, 1, 29), "乙巳", "蛇", "正月初一"),
            (new DateOnly(2026, 2, 17), "丙午", "马", "正月初一"),
            (new DateOnly(2023, 1, 22), "癸卯", "兔", "正月初一"),
            (new DateOnly(1900, 1, 31), "庚子", "鼠", "正月初一"),
        };

        foreach (var (date, ganZhi, zodiac, text) in cases)
        {
            var info = lunar.GetLunarDate(date);
            Check($"{date:yyyy-MM-dd} 干支 {ganZhi}", info.GanZhi == ganZhi, info.GanZhi);
            Check($"{date:yyyy-MM-dd} 生肖 {zodiac}", info.Zodiac == zodiac, info.Zodiac);
            Check($"{date:yyyy-MM-dd} 文本 {text}", info.Text == text, info.Text);
        }
    }

    private static void TestHolidayData()
    {
        Section("节假日数据");
        var holidays = new HolidayService();
        Check("数据覆盖 2024", holidays.SupportsYear(2024));
        Check("数据覆盖 2027", holidays.SupportsYear(2027));
        Check("数据不覆盖 1990", !holidays.SupportsYear(1990));
        Check("节日名称非空", holidays.HolidayNames.Count > 5, holidays.HolidayNames.Count.ToString());

        var springFestival = holidays.GetHoliday(new DateOnly(2027, 2, 11));
        Check("2027-02-11 为春节假期", springFestival is not null && springFestival.Kind == HolidayKind.Holiday,
            springFestival?.Name);
        Check("2027-02-11 名称含春节", springFestival?.Name.Contains("春节", StringComparison.Ordinal) == true,
            springFestival?.Name);

        var makeup = holidays.GetHoliday(new DateOnly(2027, 2, 14));
        Check("2027-02-14 为补班", makeup is not null && makeup.Kind == HolidayKind.Workday, makeup?.Name);
        Check("补班日 Badge 为班", makeup?.Badge == "班", makeup?.Badge);
        Check("补班日不算休息日", !holidays.IsRestDay(new DateOnly(2027, 2, 14)));

        var saturday = new DateOnly(2026, 12, 26);
        Check("普通周六为休息日", holidays.IsRestDay(saturday));
        var monday = new DateOnly(2026, 12, 21);
        Check("普通周一为工作日", !holidays.IsRestDay(monday));
        Check("普通日期无记录", holidays.GetHoliday(monday) is null);

        var nationalDay = holidays.GetHoliday(new DateOnly(2024, 10, 1));
        Check("2024-10-01 为国庆假期", nationalDay is not null && nationalDay.Kind == HolidayKind.Holiday,
            nationalDay?.Name);
    }

    private static void TestCalendarMonth()
    {
        Section("月视图");
        var service = new CalendarService(new LunarCalendarService(), new HolidayService());
        var month = service.GetMonth(2026, 12);

        Check("标题", month.Title == "2026年12月", month.Title);
        Check("42 格", month.Days.Count == 42, month.Days.Count.ToString());
        Check("第一天为 2026-11-30", month.Days[0].Date == new DateOnly(2026, 11, 30), month.Days[0].Date.ToString());
        Check("第二天为 2026-12-01", month.Days[1].Date == new DateOnly(2026, 12, 1), month.Days[1].Date.ToString());
        Check("11-30 不属于本月", !month.Days[0].IsCurrentMonth);
        Check("12-01 属于本月", month.Days[1].IsCurrentMonth);
        Check("12-31 属于本月", month.Days.Any(d => d.Date == new DateOnly(2026, 12, 31) && d.IsCurrentMonth));
        Check("表头以周一开始", month.WeekdayHeaders[0] == "一", month.WeekdayHeaders[0]);
        Check("12 月共 31 天", month.DayCount == 31, month.DayCount.ToString());
        Check("本月日期集合", month.DaysOfMonth.Count == 31, month.DaysOfMonth.Count.ToString());
        Check("12-13 为今天", month.Days.Any(d => d.Date == DateOnly.FromDateTime(DateTime.Today) && d.IsToday));

        var sundayFirst = service.GetMonth(2026, 12, DayOfWeek.Sunday);
        Check("周日开始时首格为 11-29", sundayFirst.Days[0].Date == new DateOnly(2026, 11, 29),
            sundayFirst.Days[0].Date.ToString());

        var day = service.GetDay(new DateOnly(2026, 2, 17));
        Check("单日农历", day.Lunar.Text == "正月初一", day.Lunar.Text);
        Check("单日春节标记", day.Holiday is not null && day.Holiday.Kind == HolidayKind.Holiday);
        Check("单日状态文本", day.StatusText.Contains("春节", StringComparison.Ordinal), day.StatusText);
        Check("周起始可配置", service.GetWeekdayHeaders()[0] == "一");
    }

    private static void TestCalendarYear()
    {
        Section("年视图");
        var service = new CalendarService(new LunarCalendarService(), new HolidayService());
        var year = service.GetYear(2026);
        Check("12 个月", year.Months.Count == 12, year.Months.Count.ToString());
        Check("标题", year.Title == "2026年", year.Title);
        var june = year.GetMonth(6);
        Check("六月标题", june is not null && june.Title == "2026年6月", june?.Title ?? "(null)");
        Check("月内格数", year.Months.All(m => m.Days.Count == 42));
    }

    private static void TestTemperatureFormatting()
    {
        Section("温度格式化");
        Check("摄氏度转换", Math.Abs(TemperatureFormatter.Convert(0, TemperatureUnit.Fahrenheit) - 32) < 0.01);
        Check("华氏度转换", Math.Abs(TemperatureFormatter.Convert(100, TemperatureUnit.Fahrenheit) - 212) < 0.01);
        Check("度数文本", TemperatureFormatter.WithDegree(21, TemperatureUnit.Celsius) == "21°", TemperatureFormatter.WithDegree(21, TemperatureUnit.Celsius));
        Check("负数取整", TemperatureFormatter.WithDegree(-2.6, TemperatureUnit.Celsius) == "-3°", TemperatureFormatter.WithDegree(-2.6, TemperatureUnit.Celsius));
        Check("符号", TemperatureFormatter.Symbol(TemperatureUnit.Celsius) == "°C");
        Check("风力文本", TemperatureFormatter.Wind(3) == "3级", TemperatureFormatter.Wind(3));
        Check("微风文本", TemperatureFormatter.Wind(0) == "微风", TemperatureFormatter.Wind(0));
    }

    private static void TestWeatherMapper()
    {
        Section("天气文本映射");
        Check("晴", WeatherConditionMapper.Map("晴") == WeatherKind.Sunny);
        Check("多云", WeatherConditionMapper.Map("多云") == WeatherKind.PartlyCloudy);
        Check("阴", WeatherConditionMapper.Map("阴") == WeatherKind.Overcast);
        Check("小雨", WeatherConditionMapper.Map("小雨") == WeatherKind.LightRain);
        Check("中雨", WeatherConditionMapper.Map("中雨") == WeatherKind.Rain);
        Check("大雨", WeatherConditionMapper.Map("大雨") == WeatherKind.HeavyRain);
        Check("暴雨", WeatherConditionMapper.Map("暴雨") == WeatherKind.HeavyRain);
        Check("雷阵雨", WeatherConditionMapper.Map("雷阵雨") == WeatherKind.Thunderstorm);
        Check("小雪", WeatherConditionMapper.Map("小雪") == WeatherKind.Snow);
        Check("雨夹雪", WeatherConditionMapper.Map("雨夹雪") == WeatherKind.Sleet);
        Check("雾", WeatherConditionMapper.Map("雾") == WeatherKind.Fog);
        Check("霾", WeatherConditionMapper.Map("霾") == WeatherKind.Haze);
        Check("大风", WeatherConditionMapper.Map("大风") == WeatherKind.Windy);
        Check("空值", WeatherConditionMapper.Map(null) == WeatherKind.Unknown);
        Section("天气代码表");
        Check("代码 0 → 晴", WeatherConditionMapper.Describe("0") == "晴");
        Check("代码 1 → 多云", WeatherConditionMapper.Describe("1") == "多云");
        Check("代码 2 → 阴", WeatherConditionMapper.Describe("2") == "阴");
        Check("代码 3 → 阵雨", WeatherConditionMapper.Describe("3") == "阵雨");
        Check("代码 9 → 大雨", WeatherConditionMapper.Describe("9") == "大雨");
        Check("代码 38 → 特强浓雾", WeatherConditionMapper.Describe("38") == "特强浓雾");
        Check("代码分类 1", WeatherConditionMapper.Map("1") == WeatherKind.PartlyCloudy);
        Check("代码分类 4", WeatherConditionMapper.Map("4") == WeatherKind.Thunderstorm);
        Check("中文原样返回", WeatherConditionMapper.Describe("多云") == "多云");
    }

    private static void TestWeatherParser()
    {
        Section("天气解析");
        var json = """
        {
          "location": { "name": "北京市", "latitude": 39.9042, "longitude": 116.4074 },
          "current": {
            "temp": -2, "feelsLike": -6.5, "humidity": 35, "weather": "晴",
            "wind": { "dirDesc": "西北风", "scale": 3, "speed": 4.2 },
            "aqi": 62, "pressure": 1024, "isDay": true,
            "sunRise": "07:31", "sunSet": "16:59"
          },
          "forecastDaily": {
            "temperature": { "value": [ { "from": 3, "to": -9 }, { "from": 4, "to": -7 } ] },
            "weather": { "value": [ { "from": "晴", "to": "晴" }, { "from": "多云", "to": "阴" } ] },
            "wind": { "value": [ { "from": { "scale": 3, "dirDesc": "西北风" }, "to": { "scale": 2, "dirDesc": "北风" } } ] },
            "aqi": { "value": [ { "from": 62 }, { "from": 70 } ] },
            "sunRiseSet": { "value": [ { "from": "07:31", "to": "16:59" } ] },
            "date": { "value": [ { "from": "2026-12-13" }, { "from": "2026-12-14" } ] }
          },
          "forecastHourly": {
            "temperature": { "value": [ { "value": -2, "datetime": "2026-12-13T15:00:00+08:00" }, { "value": -3, "datetime": "2026-12-13T16:00:00+08:00" } ] },
            "weather": { "value": [ { "value": "晴", "datetime": "2026-12-13T15:00:00+08:00" }, { "value": "多云", "datetime": "2026-12-13T16:00:00+08:00" } ] },
            "wind": { "value": [ { "value": { "scale": 3, "dirDesc": "西北风" }, "datetime": "2026-12-13T15:00:00+08:00" } ] }
          }
        }
        """;

        var fetchedAt = new DateTimeOffset(2026, 12, 13, 15, 30, 0, TimeSpan.FromHours(8));
        var snapshot = XiaomiWeatherParser.Parse(json, WeatherLocation.Beijing, fetchedAt);

        Check("含实况", snapshot.HasData);
        Check("地点名", snapshot.Location.Name == "北京市", snapshot.Location.Name);
        Check("温度", Math.Abs((snapshot.Current?.Temperature ?? 99) - -2) < 0.001);
        Check("体感", Math.Abs((snapshot.Current?.FeelsLike ?? 99) - -6.5) < 0.001);
        Check("湿度", snapshot.Current?.Humidity == 35);
        Check("天气文本", snapshot.Current?.Text == "晴");
        Check("天气分类", snapshot.Current?.Kind == WeatherKind.Sunny);
        Check("风向", snapshot.Current?.WindDirection == "西北风", snapshot.Current?.WindDirection);
        Check("风力", snapshot.Current?.WindScale == 3);
        Check("风速换算", Math.Abs((snapshot.Current?.WindSpeedKmh ?? 0) - 15.1) < 0.05, snapshot.Current?.WindSpeedKmh.ToString());
        Check("空气质量", snapshot.Current?.Aqi == 62);
        Check("空气质量文本", snapshot.Current?.AqiText == "良", snapshot.Current?.AqiText);
        Check("气压", snapshot.Current?.Pressure == 1024);
        Check("日出", snapshot.Current?.SunRise == "07:31", snapshot.Current?.SunRise);

        Check("逐日 2 天", snapshot.Daily.Count == 2, snapshot.Daily.Count.ToString());
        Check("逐日日期", snapshot.Daily[1].Date == new DateOnly(2026, 12, 14), snapshot.Daily[1].Date.ToString());
        Check("逐日最高温", Math.Abs(snapshot.Daily[0].High - 3) < 0.001);
        Check("逐日最低温", Math.Abs(snapshot.Daily[0].Low - -9) < 0.001);
        Check("逐日白天文本", snapshot.Daily[1].DayText == "多云", snapshot.Daily[1].DayText);
        Check("逐日夜间文本", snapshot.Daily[1].NightText == "阴", snapshot.Daily[1].NightText);
        Check("逐日风向", snapshot.Daily[0].WindDirection == "西北风", snapshot.Daily[0].WindDirection);
        Check("逐日空气质量", snapshot.Daily[1].Aqi == 70);
        Check("逐日日期文本", snapshot.Daily[0].DateLabel == "12月13日", snapshot.Daily[0].DateLabel);
        Check("逐日星期", snapshot.Daily[0].WeekdayLabel == "周日", snapshot.Daily[0].WeekdayLabel);

        Check("逐小时 2 条", snapshot.Hourly.Count == 2, snapshot.Hourly.Count.ToString());
        Check("逐小时温度", Math.Abs(snapshot.Hourly[1].Temperature - -3) < 0.001);
        Check("逐小时文本", snapshot.Hourly[1].Text == "多云", snapshot.Hourly[1].Text);
        Check("逐小时标签", snapshot.Hourly[0].TimeLabel == "15:00", snapshot.Hourly[0].TimeLabel);

        var broken = XiaomiWeatherParser.Parse("{\"current\":null}", WeatherLocation.Beijing, fetchedAt);
        Check("缺省数据不抛出", broken is not null);
        Check("缺省数据无实况", broken is null || !broken.HasData);
    }

    private static void TestWeatherCache()
    {
        Section("天气缓存");
        var directory = Path.Combine(Path.GetTempPath(), "caluna-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var cache = new WeatherCacheStore(directory);
            var location = new WeatherLocation { Name = "北京", Latitude = 39.9042, Longitude = 116.4074 };
            Check("初始无缓存", cache.ReadAsync(location).GetAwaiter().GetResult() is null);

            var snapshot = new WeatherSnapshot
            {
                Location = location,
                Current = new CurrentWeather { Temperature = 5, Text = "晴", Kind = WeatherKind.Sunny, Aqi = 40 },
                Daily = new[] { new DailyWeather { Date = new DateOnly(2026, 12, 13), High = 8, Low = -2 } },
                Hourly = Array.Empty<HourlyWeather>(),
                UpdatedAt = DateTimeOffset.Now,
            };

            cache.WriteAsync(snapshot).GetAwaiter().GetResult();
            var loaded = cache.ReadAsync(location).GetAwaiter().GetResult();
            Check("缓存可读取", loaded is not null);
            Check("缓存标记来源", loaded?.IsFromCache == true);
            Check("缓存温度", Math.Abs((loaded?.Current?.Temperature ?? 0) - 5) < 0.001);
            Check("缓存逐日", loaded?.Daily.Count == 1);
            Check("缓存文件已生成", Directory.GetFiles(directory, "weather-*.json").Length == 1);

            cache.Clear(location);
            Check("缓存可清除", cache.ReadAsync(location).GetAwaiter().GetResult() is null);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private static void TestSettingsService()
    {
        Section("设置持久化");
        var directory = Path.Combine(Path.GetTempPath(), "caluna-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "settings.json");
        try
        {
            var service = new SettingsService(path);
            var fired = 0;
            service.Changed += (_, _) => fired++;
            service.LoadAsync().GetAwaiter().GetResult();
            Check("默认主题为浅色", service.Settings.Appearance.Theme == ThemeMode.Light);
            Check("默认城市为北京", service.Settings.Weather.Location.IsBeijing);
            Check("默认周起始为周一", service.Settings.Calendar.FirstDayOfWeek == DayOfWeek.Monday);

            service.UpdateAsync(settings =>
            {
                settings.Appearance.Theme = ThemeMode.Dark;
                settings.Weather.RefreshMinutes = 60;
                settings.Weather.Location = new WeatherLocation { Name = "上海", Latitude = 31.23, Longitude = 121.47 };
            }).GetAwaiter().GetResult();

            Check("变更事件触发", fired == 1, fired.ToString());
            Check("文件已写入", File.Exists(path));

            var reloaded = new SettingsService(path);
            reloaded.LoadAsync().GetAwaiter().GetResult();
            Check("主题已持久化", reloaded.Settings.Appearance.Theme == ThemeMode.Dark);
            Check("刷新间隔已持久化", reloaded.Settings.Weather.RefreshMinutes == 60);
            Check("城市已持久化", reloaded.Settings.Weather.Location.Name == "上海");

            File.WriteAllText(path, "{ 这不是合法 JSON");
            var corrupted = new SettingsService(path);
            corrupted.LoadAsync().GetAwaiter().GetResult();
            Check("损坏文件回退默认值", corrupted.Settings.Appearance.Theme == ThemeMode.Light);
            Check("损坏文件被备份", Directory.GetFiles(directory, "*.corrupt-*").Length == 1);
        }
        finally
        {
            TryDelete(directory);
        }
    }

    private static void TestSettingsNormalize()
    {
        Section("设置规范化");
        var settings = AppSettings.CreateDefault();
        settings.Weather.RefreshMinutes = 7;
        settings.Weather.Location = new WeatherLocation { Name = " ", Latitude = 999, Longitude = -999 };
        settings.Appearance.AccentColor = "red";
        settings.Normalize();
        Check("刷新间隔收敛", settings.Weather.RefreshMinutes == 30, settings.Weather.RefreshMinutes.ToString());
        Check("坐标收敛", Math.Abs(settings.Weather.Location.Latitude - 39.9042) < 0.001, settings.Weather.Location.Latitude.ToString());
        Check("城市名回落", !string.IsNullOrWhiteSpace(settings.Weather.Location.Name));
        Check("强调色回落", settings.Appearance.AccentColor == "#0067C0", settings.Appearance.AccentColor);

        settings.Appearance.AccentColor = "#ff5733";
        settings.Normalize();
        Check("强调色标准化为 #RRGGBB", settings.Appearance.AccentColor == "#FF5733", settings.Appearance.AccentColor);

        settings.Appearance.AccentColor = "#B4FF5733";
        settings.Normalize();
        Check("强调色丢弃 alpha", settings.Appearance.AccentColor == "#FF5733", settings.Appearance.AccentColor);

        settings.Weather.RefreshMinutes = 0;
        settings.Normalize();
        Check("允许关闭自动刷新", settings.Weather.RefreshMinutes == 0);
    }

    private static void TestCityParser()
    {
        Section("城市解析");
        const string search = """
        {"code":0,"data":[
          {"id":"101020100","name":"上海","province":"上海","city":"上海","latitude":31.2304,"longitude":121.4737},
          {"id":"101250101","name":"浦东","province":"上海","district":"浦东新区","latitude":"31.22","longitude":"121.54"}
        ]}
        """;
        var cities = XiaomiCityParser.ParseCities(search);
        Check("搜索返回两座城市", cities.Count == 2, cities.Count.ToString());
        Check("城市名称解析", cities.Count > 0 && cities[0].Name == "上海", cities.Count > 0 ? cities[0].Name : "空");
        Check("locationKey 解析", cities.Count > 0 && cities[0].LocationKey == "101020100");
        Check("坐标解析", cities.Count > 1 && Math.Abs(cities[1].Latitude - 31.22) < 0.001);
        Check("区县解析", cities.Count > 1 && cities[1].District == "浦东新区");
        Check("转换位置对象", cities.Count > 0 && cities[0].ToLocation().Name == "上海");

        const string geo = """
        {"code":0,"data":{"id":"101010100","name":"北京市","province":"北京","district":"东城区","latitude":39.9,"longitude":116.4}}
        """;
        var city = XiaomiCityParser.ParseCity(geo);
        Check("坐标反查解析", city is not null && city.Name == "北京市");
        Check("反查带省份", city is not null && city.Province == "北京");
        Check("空响应返回空列表", XiaomiCityParser.ParseCities(string.Empty).Count == 0);
        Check("坏数据返回 null", XiaomiCityParser.ParseCity("{\"code\": 0}") is null);
    }

    private static void TryDelete(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }
}

