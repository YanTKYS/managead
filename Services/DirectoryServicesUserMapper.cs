using System.DirectoryServices;
using ManageAdTool.Models;

namespace ManageAdTool.Services;

public static class DirectoryServicesUserMapper
{
    private const int AccountDisabledFlag = 0x0002;

    public static AdUser MapUser(SearchResult r)
    {
        var userAccountControl = AdProperty.GetInt(r, "userAccountControl");

        return new AdUser
        {
            SamAccountName = AdProperty.GetString(r, "samAccountName"),
            DisplayName = AdProperty.GetString(r, "displayName"),
            Name = AdProperty.GetString(r, "name"),
            Surname = AdProperty.GetString(r, "sn"),
            GivenName = AdProperty.GetString(r, "givenName"),
            Mail = AdProperty.GetString(r, "mail"),
            Department = AdProperty.GetString(r, "department"),
            Title = AdProperty.GetString(r, "title"),
            DistinguishedName = AdProperty.GetString(r, "distinguishedName"),
            Enabled = !userAccountControl.HasValue || (userAccountControl.Value & AccountDisabledFlag) == 0,
            UserAccountControl = userAccountControl,
            AccountExpiresAt = AdProperty.GetFileTime(r, "accountExpires"),
            LastLogonAt = AdProperty.GetFileTime(r, "lastLogonTimestamp"),
            Groups = AdProperty.GetStrings(r, "memberOf").Select(AdProperty.ExtractCn).ToList()
        };
    }
}
