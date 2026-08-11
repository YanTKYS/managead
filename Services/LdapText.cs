namespace ManageAdTool.Services;

/// <summary>
/// LDAP のフィルター値と DN を扱う共通ヘルパー。
/// 認証・検索・OU 判定で同じ実装を重複させないため、ここだけで管理する。
/// </summary>
internal static class LdapText
{
    /// <summary>検索フィルターに埋め込む値をエスケープする。</summary>
    public static string EscapeFilterValue(string value)
        => value
            .Replace("\\", "\\5c")
            .Replace("*", "\\2a")
            .Replace("(", "\\28")
            .Replace(")", "\\29")
            .Replace("\0", "\\00");

    /// <summary>DN が指定した OU の配下かどうかを判定する。</summary>
    public static bool IsUnderOu(string distinguishedName, string ouDn)
        => !string.IsNullOrWhiteSpace(distinguishedName)
            && !string.IsNullOrWhiteSpace(ouDn)
            && distinguishedName.EndsWith($",{ouDn}", StringComparison.OrdinalIgnoreCase);
}
