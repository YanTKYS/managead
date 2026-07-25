using System.Reflection;

namespace ManageAdTool.Services;

/// <summary>
/// アプリのバージョン情報。監査ログや戻し用メモに埋め込む値をここだけで管理する。
/// リリースビルドは <c>-p:Version=...</c> で埋め込まれた値を返す。
/// </summary>
public static class AppInfo
{
    public static string Version { get; } = ResolveVersion();

    private static string ResolveVersion()
    {
        var assembly = typeof(AppInfo).Assembly;

        // InformationalVersion には "1.0.1+<commit>" の形式が入る場合があるためメタデータ部を除く。
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
            return informational.Split('+')[0];

        return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    }
}
