using System.DirectoryServices;
using ManageAdTool.Models;

namespace ManageAdTool.Services;

public static class DirectoryServicesComputerMapper
{
    private const int AccountDisabledFlag = 0x0002;

    public static AdComputer MapComputer(SearchResult r)
    {
        var userAccountControl = AdProperty.GetInt(r, "userAccountControl");

        return new AdComputer
        {
            Name = AdProperty.GetString(r, "name"),
            SamAccountName = AdProperty.GetString(r, "sAMAccountName"),
            DnsHostName = AdProperty.GetString(r, "dNSHostName"),
            OperatingSystem = AdProperty.GetString(r, "operatingSystem"),
            Description = AdProperty.GetString(r, "description"),
            DistinguishedName = AdProperty.GetString(r, "distinguishedName"),
            Enabled = !userAccountControl.HasValue || (userAccountControl.Value & AccountDisabledFlag) == 0,
            LastLogonAt = AdProperty.GetFileTime(r, "lastLogonTimestamp"),
            WhenCreated = AdProperty.GetGeneralizedTime(r, "whenCreated"),
            WhenChanged = AdProperty.GetGeneralizedTime(r, "whenChanged"),
            Groups = AdProperty.GetStrings(r, "memberOf").Select(AdProperty.ExtractCn).ToList()
        };
    }
}
