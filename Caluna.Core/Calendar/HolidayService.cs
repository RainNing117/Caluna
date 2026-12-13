using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Caluna.Core.Models;

namespace Caluna.Core.Calendar;

/// <summary>
/// 节假日查询服务，数据来源于内嵌的 chinese-days 数据集（覆盖 2004-2027 年）。
/// </summary>
public interface IHolidayService
{
    /// <summary>查询指定日期的节假日 / 调休信息，普通日期返回 null。</summary>
    HolidayInfo? GetHoliday(DateOnly date);

    /// <summary>该日期是否休息日（法定节假日，或没有补班的周末）。</summary>
    bool IsRestDay(DateOnly date);

    /// <summary>数据集中出现过的所有节日名称（去重、按首次出现排序）。</summary>
    IReadOnlyList<string> HolidayNames { get; }

    /// <summary>数据集覆盖的日期范围。</summary>
    (DateOnly Min, DateOnly Max) SupportedRange { get; }

    /// <summary>指定年份是否在数据集覆盖范围内。</summary>
    bool SupportsYear(int year);
}

/// <inheritdoc />
public sealed class HolidayService : IHolidayService
{
    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    private readonly Lazy<HolidayData> _data = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    private sealed class HolidayData
    {
        public Dictionary<DateOnly, HolidayInfo> Days { get; } = new();

        public List<string> Names { get; } = new();

        public DateOnly Min { get; set; } = new(2004, 1, 1);

        public DateOnly Max { get; set; } = new(2027, 12, 31);
    }

    public IReadOnlyList<string> HolidayNames => _data.Value.Names;

    public (DateOnly Min, DateOnly Max) SupportedRange => (_data.Value.Min, _data.Value.Max);

    public bool SupportsYear(int year) => year >= _data.Value.Min.Year && year <= _data.Value.Max.Year;

    public HolidayInfo? GetHoliday(DateOnly date) =>
        _data.Value.Days.TryGetValue(date, out var info) ? info : null;

    public bool IsRestDay(DateOnly date)
    {
        var holiday = GetHoliday(date);
        return holiday is not null
            ? holiday.Kind == HolidayKind.Holiday
            : date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
    }

    private static HolidayData Load()
    {
        var data = new HolidayData();
        var assembly = typeof(HolidayService).GetTypeInfo().Assembly;
        using var stream = assembly.GetManifestResourceStream("Caluna.Core.Data.chinese-days.json")
                           ?? throw new InvalidOperationException("缺少内嵌资源 chinese-days.json。");
        using var document = JsonDocument.Parse(stream, JsonOptions);
        var root = document.RootElement;

        var inLieu = new HashSet<DateOnly>();
        if (root.TryGetProperty("inLieuDays", out var inLieuElement))
        {
            foreach (var property in inLieuElement.EnumerateObject())
            {
                if (TryParseDate(property.Name, out var date))
                {
                    inLieu.Add(date);
                }
            }
        }

        if (root.TryGetProperty("holidays", out var holidaysElement))
        {
            foreach (var property in holidaysElement.EnumerateObject())
            {
                if (!TryParseDate(property.Name, out var date))
                {
                    continue;
                }

                var (en, zh) = ParseDescription(property.Value);
                data.Days[date] = new HolidayInfo
                {
                    Date = date,
                    Kind = HolidayKind.Holiday,
                    Name = zh,
                    NameEn = en,
                    IsInLieu = inLieu.Contains(date),
                };
                Track(data, zh, date);
            }
        }

        // 调休日若没有出现在 holidays 中，同样视为休息日
        foreach (var date in inLieu)
        {
            if (!data.Days.ContainsKey(date))
            {
                data.Days[date] = new HolidayInfo
                {
                    Date = date,
                    Kind = HolidayKind.Holiday,
                    Name = "调休",
                    NameEn = "InLieu",
                    IsInLieu = true,
                };
                Track(data, "调休", date);
            }
        }

        if (root.TryGetProperty("workdays", out var workdaysElement))
        {
            foreach (var property in workdaysElement.EnumerateObject())
            {
                if (!TryParseDate(property.Name, out var date))
                {
                    continue;
                }

                var (en, zh) = ParseDescription(property.Value);
                data.Days[date] = new HolidayInfo
                {
                    Date = date,
                    Kind = HolidayKind.Workday,
                    Name = zh,
                    NameEn = en,
                    IsInLieu = false,
                };
                Track(data, zh, date);
            }
        }

        if (data.Days.Count > 0)
        {
            data.Min = data.Days.Keys.Min();
            data.Max = data.Days.Keys.Max();
        }

        return data;
    }

    private static void Track(HolidayData data, string name, DateOnly date)
    {
        if (!string.IsNullOrWhiteSpace(name) && !data.Names.Contains(name))
        {
            data.Names.Add(name);
        }
    }

    private static (string En, string Zh) ParseDescription(JsonElement element)
    {
        var raw = element.ValueKind == JsonValueKind.String ? element.GetString() ?? string.Empty : string.Empty;
        var parts = raw.Split(',', StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => (string.Empty, string.Empty),
            1 => (parts[0], parts[0]),
            _ => (parts[0], parts[1]),
        };
    }

    private static bool TryParseDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
