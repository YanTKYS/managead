using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ManageAdTool.Services;

public class ReferenceAuditLogger
{
    private readonly string _path;
    private readonly string _executor;
    private readonly string _machineName;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public ReferenceAuditLogger(string path, string executor = "", string machineName = "")
    {
        _path = path;
        _executor = executor;
        _machineName = machineName;
    }

    public void Log(string action, string target, int resultCount, bool success, string message = "")
        => Append(new
        {
            timestamp = DateTimeOffset.Now,
            action,
            executor = _executor,
            machineName = _machineName,
            target,
            resultCount,
            success,
            message
        });

    public void LogGpoSimulation(string executor, string targetUser, string targetComputer, string simulationType, int resultCount)
        => Append(new
        {
            timestamp = DateTimeOffset.Now,
            action = "GpoSimulation",
            executor,
            simulationType,
            targetUser,
            targetComputer,
            resultCount,
        });

    public void LogOperationPlan(string executor, string targetSam, int attrChangeCount, int groupAddCount, int groupRemoveCount)
        => Append(new
        {
            timestamp = DateTimeOffset.Now,
            action = "OperationPlanCreated",
            executor,
            targetUser = targetSam,
            plannedAttributeChanges = attrChangeCount,
            plannedGroupAdds = groupAddCount,
            plannedGroupRemoves = groupRemoveCount,
        });

    private void Append(object entry)
    {
        try
        {
            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

            File.AppendAllText(_path, JsonSerializer.Serialize(entry, _jsonOptions) + Environment.NewLine);
        }
        catch
        {
            // 参照ログの書き込み失敗で参照操作を妨げない。
        }
    }
}
