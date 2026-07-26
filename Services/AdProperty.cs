using System.DirectoryServices;
using System.Globalization;
using System.Reflection;

namespace ManageAdTool.Services;

/// <summary>
/// SearchResult から属性値を取り出す共通ヘルパー。
/// ユーザー・コンピュータ・グループの各マッパーで同じ変換処理を重複させないため、ここに集約する。
/// </summary>
internal static class AdProperty
{
    public static object? GetValue(SearchResult r, string name)
        => r.Properties.Contains(name) && r.Properties[name].Count > 0 ? r.Properties[name][0] : null;

    public static string GetString(SearchResult r, string name, string fallback = "")
        => GetValue(r, name)?.ToString() ?? fallback;

    public static int? GetInt(SearchResult r, string name)
    {
        var raw = GetValue(r, name);
        if (raw is int intValue) return intValue;
        return int.TryParse(raw?.ToString(), out var parsed) ? parsed : null;
    }

    public static IReadOnlyList<string> GetStrings(SearchResult r, string name)
    {
        if (!r.Properties.Contains(name)) return Array.Empty<string>();

        var values = new List<string>(r.Properties[name].Count);
        foreach (var value in r.Properties[name])
            values.Add(value?.ToString() ?? string.Empty);
        return values;
    }

    /// <summary>
    /// accountExpires / lastLogonTimestamp のような FILETIME 属性を読む。
    /// 0（未設定）と long.MaxValue（無期限）は値なしとして null を返す。
    /// </summary>
    public static DateTimeOffset? GetFileTime(SearchResult r, string name)
    {
        var fileTime = ToInt64(GetValue(r, name));
        if (!fileTime.HasValue || fileTime.Value <= 0 || fileTime.Value == long.MaxValue) return null;
        try
        {
            return DateTimeOffset.FromFileTime(fileTime.Value);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>whenCreated / whenChanged のような GeneralizedTime 属性を読む。</summary>
    public static DateTimeOffset? GetGeneralizedTime(SearchResult r, string name)
    {
        var raw = GetValue(r, name);
        if (raw is DateTime dateTime)
        {
            // GeneralizedTime は UTC だが、ADSI が Kind 付き（ローカル時刻）で返す場合もある。
            // Kind と offset が矛盾すると DateTimeOffset の生成で例外になるため分けて扱う。
            return dateTime.Kind == DateTimeKind.Unspecified
                ? new DateTimeOffset(dateTime, TimeSpan.Zero)
                : new DateTimeOffset(dateTime);
        }

        var text = raw?.ToString();
        if (string.IsNullOrEmpty(text)) return null;

        var core = text.Split('.')[0];
        if (DateTime.TryParseExact(core, "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
            return new DateTimeOffset(parsed, TimeSpan.Zero);

        return null;
    }

    /// <summary>DN の先頭 RDN から CN 値を取り出す（例: CN=Taro,OU=Users,DC=... → Taro）。</summary>
    public static string ExtractCn(string dn)
    {
        var first = dn.Split(',').FirstOrDefault() ?? dn;
        return first.StartsWith("CN=", StringComparison.OrdinalIgnoreCase) ? first[3..] : first;
    }

    /// <summary>COM の IADsLargeInteger（HighPart / LowPart）も含めて long へ変換する。</summary>
    private static long? ToInt64(object? value)
    {
        if (value is null) return null;
        if (value is long longValue) return longValue;
        if (long.TryParse(value.ToString(), out var parsed)) return parsed;

        var type = value.GetType();
        try
        {
            var highPart = Convert.ToInt64(type.InvokeMember("HighPart", BindingFlags.GetProperty, null, value, null));
            var lowPart = Convert.ToInt64(type.InvokeMember("LowPart", BindingFlags.GetProperty, null, value, null));
            return (highPart << 32) + (lowPart & 0xffffffffL);
        }
        catch
        {
            return null;
        }
    }
}
