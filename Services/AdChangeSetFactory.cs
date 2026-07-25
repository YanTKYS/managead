using ManageAdTool.Models;

namespace ManageAdTool.Services;

/// <summary>
/// 差分（ChangeSet）生成の共通実装。
/// IAdService の実装ごとに同じ比較ロジックを重複させないため、ここだけで管理する。
/// </summary>
public static class AdChangeSetFactory
{
    public static ChangeSet ForUser(AdUser current, string newMail, string newDisplayName, string newSurname, string newGivenName)
    {
        var changeSet = new ChangeSet
        {
            TargetSamAccountName = current.SamAccountName,
            TargetDisplayName = current.DisplayName
        };

        AddIfChanged(changeSet, EditableAttributeDefs.Mail, current.Mail, newMail);
        AddIfChanged(changeSet, EditableAttributeDefs.DisplayName, current.DisplayName, newDisplayName);
        AddIfChanged(changeSet, EditableAttributeDefs.Surname, current.Surname, newSurname);
        AddIfChanged(changeSet, EditableAttributeDefs.GivenName, current.GivenName, newGivenName);
        return changeSet;
    }

    public static ChangeSet ForComputerDescription(AdComputer current, string newDescription)
    {
        var changeSet = new ChangeSet
        {
            TargetSamAccountName = current.Name,
            TargetDisplayName = current.DnsHostName
        };

        AddIfChanged(changeSet, EditableComputerAttributeDefs.Description, current.Description, newDescription);
        return changeSet;
    }

    private static void AddIfChanged(ChangeSet changeSet, AttributeDef attribute, string before, string after)
    {
        if (string.Equals(before, after, StringComparison.Ordinal)) return;

        changeSet.Changes.Add(new FieldChange(attribute.DisplayName, before, after)
        {
            LdapAttribute = attribute.LdapAttribute
        });
    }
}
