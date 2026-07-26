using System.DirectoryServices;
using ManageAdTool.Models;

namespace ManageAdTool.Services;

public class DirectoryServicesAdReadService : IAdService
{
    private const int SearchPageSize = 200;

    private readonly AppPolicy _policy;
    private string? _cachedDefaultNamingContext;

    public DirectoryServicesAdReadService(AppPolicy policy)
    {
        _policy = policy;
    }

    public IReadOnlyList<AdUser> SearchUsers(string keyword)
        => SearchUsers(new AdUserSearchCriteria { Keyword = keyword });

    public IReadOnlyList<AdUser> SearchUsers(AdUserSearchCriteria criteria)
    {
        var keyword = criteria.Keyword.Trim();
        if (string.IsNullOrWhiteSpace(keyword) || keyword.Length <= 1) return Array.Empty<AdUser>();

        try
        {
            return Search<AdUser>(GetSearchBases(), BuildUserSearchFilter(criteria), AddSearchUserProperties, MapUserUnlessExcluded);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("AD検索の実行中にエラーが発生しました。", ex);
        }
    }

    public AdUser? GetUser(string samAccountName)
    {
        try
        {
            foreach (var baseDn in GetSearchBases())
            {
                using var root = new DirectoryEntry($"LDAP://{baseDn}");
                using var ds = new DirectorySearcher(root)
                {
                    Filter = $"(&(objectClass=user)(sAMAccountName={EscapeLdap(samAccountName)}))"
                };
                AddDetailUserProperties(ds);
                var r = ds.FindOne();
                if (r is null) continue;
                var user = DirectoryServicesUserMapper.MapUser(r);
                if (IsExcluded(user.SamAccountName)) return null;
                return user;
            }
            return null;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("ADユーザー取得の実行中にエラーが発生しました。", ex);
        }
    }

    public IReadOnlyList<string> GetUserGroups(string samAccountName)
    {
        var user = GetUser(samAccountName);
        return user?.Groups ?? Array.Empty<string>();
    }

    public IReadOnlyList<AdGroup> SearchGroups(string keyword)
    {
        var term = keyword.Trim();
        if (string.IsNullOrWhiteSpace(term) || term.Length <= 1) return Array.Empty<AdGroup>();

        try
        {
            var escaped = EscapeLdap(term);
            var groups = Search<AdGroup>(
                GetGroupSearchBases(),
                $"(&(objectClass=group)(|(cn=*{escaped}*)(name=*{escaped}*)(sAMAccountName=*{escaped}*)))",
                ds => ds.PropertiesToLoad.AddRange(new[] { "cn", "name", "distinguishedName" }),
                r => new AdGroup
                {
                    Name = AdProperty.GetString(r, "cn", AdProperty.GetString(r, "name")),
                    DistinguishedName = AdProperty.GetString(r, "distinguishedName")
                });

            return groups.OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("ADグループ検索の実行中にエラーが発生しました。", ex);
        }
    }

    public IReadOnlyList<AdUser> GetGroupMembers(string groupName)
    {
        try
        {
            var groupDn = ResolveGroupDistinguishedName(groupName);
            if (string.IsNullOrWhiteSpace(groupDn)) return Array.Empty<AdUser>();

            var members = Search<AdUser>(
                GetSearchBases(),
                $"(&(objectClass=user)(!(objectClass=computer))(memberOf={EscapeLdap(groupDn)}))",
                AddSearchUserProperties,
                MapUserUnlessExcluded);

            return members.OrderBy(u => u.SamAccountName, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("ADグループメンバー取得の実行中にエラーが発生しました。", ex);
        }
    }

    public ChangeSet BuildChangeSet(AdUser current, string newMail, string newDisplayName, string newSurname, string newGivenName)
        => AdChangeSetFactory.ForUser(current, newMail, newDisplayName, newSurname, newGivenName);

    public IReadOnlyList<AdComputer> SearchComputers(AdComputerSearchCriteria criteria)
    {
        var keyword = criteria.Keyword.Trim();
        if (string.IsNullOrWhiteSpace(keyword) || keyword.Length <= 1) return Array.Empty<AdComputer>();

        try
        {
            return Search<AdComputer>(GetComputerSearchBases(), BuildComputerSearchFilter(criteria), AddSearchComputerProperties, MapComputerUnlessExcluded);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("ADコンピュータ検索の実行中にエラーが発生しました。", ex);
        }
    }

    public IReadOnlyList<AdUser> SearchInactiveUsers(int inactiveDays)
    {
        var cutoffFileTime = DateTimeOffset.UtcNow.AddDays(-inactiveDays).ToFileTime();

        try
        {
            var users = Search<AdUser>(
                GetSearchBases(),
                $"(&(objectClass=user)(!(objectClass=computer))(|(!(lastLogonTimestamp=*))(lastLogonTimestamp<={cutoffFileTime})))",
                AddSearchUserProperties,
                MapUserUnlessExcluded);

            return users
                .OrderBy(u => u.LastLogonAt ?? DateTimeOffset.MinValue)
                .ThenBy(u => u.SamAccountName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("未ログインユーザー検索の実行中にエラーが発生しました。", ex);
        }
    }

    public IReadOnlyList<AdComputer> SearchInactiveComputers(int inactiveDays)
    {
        var cutoffFileTime = DateTimeOffset.UtcNow.AddDays(-inactiveDays).ToFileTime();

        try
        {
            var computers = Search<AdComputer>(
                GetComputerSearchBases(),
                $"(&(objectClass=computer)(|(!(lastLogonTimestamp=*))(lastLogonTimestamp<={cutoffFileTime})))",
                AddSearchComputerProperties,
                MapComputerUnlessExcluded);

            return computers
                .OrderBy(c => c.LastLogonAt ?? DateTimeOffset.MinValue)
                .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("未ログインコンピュータ検索の実行中にエラーが発生しました。", ex);
        }
    }

    public AdComputer? GetComputer(string name)
    {
        try
        {
            foreach (var baseDn in GetComputerSearchBases())
            {
                using var root = new DirectoryEntry($"LDAP://{baseDn}");
                using var ds = new DirectorySearcher(root)
                {
                    Filter = $"(&(objectClass=computer)(name={EscapeLdap(name)}))"
                };
                AddDetailComputerProperties(ds);
                var r = ds.FindOne();
                if (r is null) continue;
                var computer = DirectoryServicesComputerMapper.MapComputer(r);
                if (IsComputerExcluded(computer.Name)) return null;
                return computer;
            }
            return null;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("ADコンピュータ取得の実行中にエラーが発生しました。", ex);
        }
    }

    public IReadOnlyList<string> GetComputerGroups(string name)
    {
        var computer = GetComputer(name);
        return computer?.Groups ?? Array.Empty<string>();
    }

    public AdGroupDetail? GetGroupDetail(string groupNameOrDn)
    {
        try
        {
            var groupDn = LooksLikeDistinguishedName(groupNameOrDn)
                ? groupNameOrDn
                : ResolveGroupDistinguishedName(groupNameOrDn);
            if (string.IsNullOrWhiteSpace(groupDn)) return null;

            string groupName;
            string groupDescription;
            int? primaryGroupToken;
            IReadOnlyList<string> memberOfNames;

            using (var root = new DirectoryEntry($"LDAP://{groupDn}"))
            using (var ds = new DirectorySearcher(root) { Filter = "(objectClass=group)", SearchScope = SearchScope.Base })
            {
                ds.PropertiesToLoad.AddRange(new[] { "cn", "description", "memberOf", "primaryGroupToken" });
                var r = ds.FindOne();
                if (r is null) return null;
                groupName = AdProperty.GetString(r, "cn", groupNameOrDn);
                groupDescription = AdProperty.GetString(r, "description");
                primaryGroupToken = AdProperty.GetInt(r, "primaryGroupToken");
                memberOfNames = AdProperty.GetStrings(r, "memberOf")
                    .Select(AdProperty.ExtractCn)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            var userMembers = new List<AdUser>();
            var computerNames = new List<string>();
            var groupNames = new List<string>();
            var directMemberDns = ReadGroupMemberDns(groupDn);

            foreach (var memberDn in directMemberDns)
            {
                var member = ReadGroupMember(memberDn);
                if (member.User is not null) userMembers.Add(member.User);
                else if (!string.IsNullOrWhiteSpace(member.ComputerName)) computerNames.Add(member.ComputerName);
                else if (!string.IsNullOrWhiteSpace(member.GroupName)) groupNames.Add(member.GroupName);
            }

            // member 属性が読めない環境向けのフォールバック。
            // 直接メンバーを優先し、0件の場合のみ backlink(memberOf) 検索を試す。
            if (directMemberDns.Count == 0)
            {
                var escapedGroupDn = EscapeLdap(groupDn);
                var defaultBase = new[] { GetDefaultNamingContext() };

                userMembers.AddRange(Search<AdUser>(
                    defaultBase,
                    $"(&(objectClass=user)(!(objectClass=computer))(memberOf={escapedGroupDn}))",
                    AddSearchUserProperties,
                    DirectoryServicesUserMapper.MapUser));

                computerNames.AddRange(Search<string>(
                    defaultBase,
                    $"(&(objectClass=computer)(memberOf={escapedGroupDn}))",
                    ds => ds.PropertiesToLoad.Add("name"),
                    r => AdProperty.GetString(r, "name")));

                groupNames.AddRange(Search<string>(
                    defaultBase,
                    $"(&(objectClass=group)(memberOf={escapedGroupDn}))",
                    ds => ds.PropertiesToLoad.Add("cn"),
                    r => AdProperty.GetString(r, "cn")));
            }

            if (primaryGroupToken.HasValue)
            {
                var existingSams = new HashSet<string>(userMembers.Select(u => u.SamAccountName), StringComparer.OrdinalIgnoreCase);
                foreach (var primaryMember in SearchUsersByPrimaryGroupId(primaryGroupToken.Value))
                {
                    if (existingSams.Add(primaryMember.SamAccountName)) userMembers.Add(primaryMember);
                }
            }

            return new AdGroupDetail
            {
                Name = groupName,
                DistinguishedName = groupDn,
                Description = groupDescription,
                UserMembers = userMembers.OrderBy(u => u.SamAccountName, StringComparer.OrdinalIgnoreCase).ToList(),
                ComputerMemberNames = computerNames.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(),
                GroupMemberNames = groupNames.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(),
                MemberOfNames = memberOfNames
            };
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("ADグループ詳細取得の実行中にエラーが発生しました。", ex);
        }
    }

    public AdUser? FindUserForGroupAdd(string samAccountName)
    {
        try
        {
            using var root = new DirectoryEntry($"LDAP://{GetDefaultNamingContext()}");
            using var ds = new DirectorySearcher(root)
            {
                Filter = $"(&(objectClass=user)(!(objectClass=computer))(sAMAccountName={EscapeLdap(samAccountName)}))"
            };
            AddSearchUserProperties(ds);
            var r = ds.FindOne();
            return r is null ? null : DirectoryServicesUserMapper.MapUser(r);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("ADユーザー検索の実行中にエラーが発生しました。", ex);
        }
    }

    public ChangeSet BuildComputerChangeSet(AdComputer current, string newDescription)
        => AdChangeSetFactory.ForComputerDescription(current, newDescription);

    public IReadOnlyList<GpoSimulationResult> SimulateGpo(string? userSam, string? computerName)
    {
        try
        {
            var defaultBase = GetDefaultNamingContext();
            var containerChain = new List<string>();

            if (!string.IsNullOrWhiteSpace(userSam))
            {
                var user = FindUserForGroupAdd(userSam);
                if (user is null || string.IsNullOrWhiteSpace(user.DistinguishedName))
                    throw new InvalidOperationException($"ユーザー「{userSam}」がADに見つかりません。sAMAccountName を確認してください。");
                AddContainers(containerChain, ExtractOuChain(user.DistinguishedName, defaultBase));
            }

            if (!string.IsNullOrWhiteSpace(computerName))
            {
                var computerDn = FindObjectDnForSimulation(computerName, isComputer: true, defaultBase);
                if (string.IsNullOrWhiteSpace(computerDn))
                    throw new InvalidOperationException($"コンピュータ「{computerName}」がADに見つかりません。コンピュータ名を確認してください。");
                AddContainers(containerChain, ExtractOuChain(computerDn, defaultBase));
            }

            if (containerChain.Count == 0) return Array.Empty<GpoSimulationResult>();

            var results = new List<GpoSimulationResult>();
            foreach (var container in containerChain)
            {
                foreach (var (gpoDn, linkFlags) in ReadGpoLinks(container))
                {
                    var info = ReadGpoInfo(gpoDn);
                    if (info is null) continue;

                    var linkEnabled = (linkFlags & 1) == 0;
                    var enforced = (linkFlags & 2) == 2;
                    var appliesTo = info.GpoFlags switch
                    {
                        1 => "コンピュータ",
                        2 => "ユーザー",
                        3 => "(全設定無効)",
                        _ => "両方"
                    };
                    var remarksItems = new List<string>();
                    if (!linkEnabled) remarksItems.Add("リンク無効");
                    if (info.GpoFlags == 3) remarksItems.Add("GPO全体無効");

                    results.Add(new GpoSimulationResult
                    {
                        GpoName = info.DisplayName,
                        GpoId = info.Guid,
                        AppliesTo = appliesTo,
                        LinkedOuDn = container,
                        LinkEnabled = linkEnabled,
                        Enforced = enforced,
                        Remarks = string.Join("; ", remarksItems)
                    });
                }
            }
            return results;
        }
        catch (InvalidOperationException) { throw; }
        catch (Exception ex)
        {
            throw new InvalidOperationException("GPOシミュレーションの実行中にエラーが発生しました。", ex);
        }
    }

    /// <summary>
    /// 検索ベース（許可OU）を順に検索する共通処理。
    /// MaxSearchResults は「全ベース合計」の上限として扱い、SearchResultCollection は必ず解放する。
    /// map が null を返した結果は対象外として読み飛ばす。
    /// </summary>
    private List<T> Search<T>(IEnumerable<string> baseDns, string filter,
        Action<DirectorySearcher> addProperties, Func<SearchResult, T?> map) where T : class
    {
        var results = new List<T>();
        // MaxSearchResults が未設定・不正値の場合は上限なしとして扱う（設定は AppPolicyProvider で 1 以上に補正される）。
        var maxResults = _policy.MaxSearchResults > 0 ? _policy.MaxSearchResults : int.MaxValue;

        foreach (var baseDn in baseDns)
        {
            var remaining = maxResults - results.Count;
            if (remaining <= 0) break;

            using var root = new DirectoryEntry($"LDAP://{baseDn}");
            using var ds = new DirectorySearcher(root)
            {
                Filter = filter,
                PageSize = SearchPageSize,
                SizeLimit = remaining
            };
            addProperties(ds);

            // SearchResultCollection は明示的に解放しないとネイティブハンドルが残る。
            using var found = ds.FindAll();
            foreach (SearchResult r in found)
            {
                var item = map(r);
                if (item is null) continue;
                results.Add(item);
                if (results.Count >= maxResults) break;
            }
        }

        return results;
    }

    private AdUser? MapUserUnlessExcluded(SearchResult r)
    {
        var user = DirectoryServicesUserMapper.MapUser(r);
        return IsExcluded(user.SamAccountName) ? null : user;
    }

    private AdComputer? MapComputerUnlessExcluded(SearchResult r)
    {
        var computer = DirectoryServicesComputerMapper.MapComputer(r);
        return IsComputerExcluded(computer.Name) ? null : computer;
    }

    private static void AddContainers(List<string> containerChain, IEnumerable<string> containers)
    {
        foreach (var container in containers)
        {
            if (!containerChain.Any(c => string.Equals(c, container, StringComparison.OrdinalIgnoreCase)))
                containerChain.Add(container);
        }
    }

    private string FindObjectDnForSimulation(string name, bool isComputer, string defaultBase)
    {
        try
        {
            var filter = isComputer
                ? $"(&(objectClass=computer)(name={EscapeLdap(name)}))"
                : $"(&(objectClass=user)(!(objectClass=computer))(sAMAccountName={EscapeLdap(name)}))";
            using var root = new DirectoryEntry($"LDAP://{defaultBase}");
            using var ds = new DirectorySearcher(root) { Filter = filter };
            ds.PropertiesToLoad.Add("distinguishedName");
            var r = ds.FindOne();
            return r is null ? string.Empty : AdProperty.GetString(r, "distinguishedName");
        }
        catch { return string.Empty; }
    }

    private static List<string> ExtractOuChain(string objectDn, string domainBase)
    {
        var parts = objectDn.Split(',');
        var dcIdx = Array.FindIndex(parts, p => p.StartsWith("DC=", StringComparison.OrdinalIgnoreCase));
        if (dcIdx < 0) return new List<string>();

        var ous = parts[..dcIdx]
            .Where(p => p.StartsWith("OU=", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var chain = new List<string> { domainBase };
        for (int i = ous.Length - 1; i >= 0; i--)
        {
            var suffix = i < ous.Length - 1
                ? string.Join(",", ous[(i + 1)..]) + "," + domainBase
                : domainBase;
            chain.Add(ous[i] + "," + suffix);
        }
        return chain;
    }

    private static List<(string GpoDn, int Flags)> ReadGpoLinks(string containerDn)
    {
        try
        {
            using var root = new DirectoryEntry($"LDAP://{containerDn}");
            using var ds = new DirectorySearcher(root) { Filter = "(objectClass=*)", SearchScope = SearchScope.Base };
            ds.PropertiesToLoad.Add("gpLink");
            var r = ds.FindOne();
            if (r is null) return new List<(string, int)>();
            var gpLink = AdProperty.GetString(r, "gpLink");
            return string.IsNullOrEmpty(gpLink) ? new List<(string, int)>() : ParseGpLink(gpLink);
        }
        catch { return new List<(string, int)>(); }
    }

    private static List<(string GpoDn, int Flags)> ParseGpLink(string gpLink)
    {
        var results = new List<(string, int)>();
        foreach (var entry in gpLink.Split(new[] { '[', ']' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var sep = entry.LastIndexOf(';');
            if (sep < 0) continue;
            var ldapPath = entry[..sep];
            if (!int.TryParse(entry[(sep + 1)..], out var flags)) continue;
            var dn = ldapPath.StartsWith("LDAP://", StringComparison.OrdinalIgnoreCase) ? ldapPath[7..] : ldapPath;
            if (!string.IsNullOrWhiteSpace(dn)) results.Add((dn, flags));
        }
        return results;
    }

    private record GpoInfo(string DisplayName, string Guid, int GpoFlags);

    private static GpoInfo? ReadGpoInfo(string gpoDn)
    {
        try
        {
            using var root = new DirectoryEntry($"LDAP://{gpoDn}");
            using var ds = new DirectorySearcher(root) { Filter = "(objectClass=groupPolicyContainer)", SearchScope = SearchScope.Base };
            ds.PropertiesToLoad.AddRange(new[] { "cn", "displayName", "flags" });
            var r = ds.FindOne();
            if (r is null) return null;
            var cn = AdProperty.GetString(r, "cn");
            var displayName = AdProperty.GetString(r, "displayName", cn);
            return new GpoInfo(displayName, cn, AdProperty.GetInt(r, "flags") ?? 0);
        }
        catch { return null; }
    }

    private string BuildUserSearchFilter(AdUserSearchCriteria criteria)
    {
        var keyword = EscapeLdap(criteria.Keyword.Trim());
        var filters = new List<string>
        {
            "(objectClass=user)",
            "(!(objectClass=computer))",
            $"(|(sAMAccountName=*{keyword}*)(displayName=*{keyword}*)(name=*{keyword}*)(mail=*{keyword}*))"
        };

        if (!string.IsNullOrWhiteSpace(criteria.Department)) filters.Add($"(department=*{EscapeLdap(criteria.Department.Trim())}*)");
        if (criteria.HasMail == true) filters.Add("(mail=*)");
        if (criteria.HasMail == false) filters.Add("(!(mail=*))");
        if (!criteria.IncludeDisabled) filters.Add("(!(userAccountControl:1.2.840.113556.1.4.803:=2))");

        return $"(&{string.Concat(filters)})";
    }

    private IReadOnlyList<AdUser> SearchUsersByPrimaryGroupId(int primaryGroupId)
        => Search<AdUser>(
            new[] { GetDefaultNamingContext() },
            $"(&(objectClass=user)(!(objectClass=computer))(primaryGroupID={primaryGroupId}))",
            AddSearchUserProperties,
            MapUserUnlessExcluded);

    private static IReadOnlyList<string> ReadGroupMemberDns(string groupDn)
    {
        var members = new List<string>();
        const int pageSize = 1500;
        var start = 0;

        while (true)
        {
            using var root = new DirectoryEntry($"LDAP://{groupDn}");
            using var ds = new DirectorySearcher(root)
            {
                Filter = "(objectClass=group)",
                SearchScope = SearchScope.Base
            };

            ds.PropertiesToLoad.Add($"member;range={start}-{start + pageSize - 1}");
            var result = ds.FindOne();
            if (result is null) break;

            var rangePropertyName = result.Properties.PropertyNames
                .Cast<string>()
                .FirstOrDefault(name => name.StartsWith("member;range=", StringComparison.OrdinalIgnoreCase));

            if (rangePropertyName is null)
            {
                members.AddRange(AdProperty.GetStrings(result, "member"));
                break;
            }

            members.AddRange(AdProperty.GetStrings(result, rangePropertyName));
            if (rangePropertyName.EndsWith("-*", StringComparison.Ordinal)) break;
            start += pageSize;
        }

        return members
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static (AdUser? User, string ComputerName, string GroupName) ReadGroupMember(string memberDn)
    {
        using var root = new DirectoryEntry($"LDAP://{memberDn}");
        using var ds = new DirectorySearcher(root) { Filter = "(objectClass=*)", SearchScope = SearchScope.Base };
        ds.PropertiesToLoad.AddRange(new[]
        {
            "objectClass", "samAccountName", "displayName", "name", "sn", "givenName", "mail", "department",
            "title", "distinguishedName", "lastLogonTimestamp", "accountExpires", "userAccountControl", "cn"
        });

        var r = ds.FindOne();
        if (r is null) return (null, string.Empty, string.Empty);

        var classes = AdProperty.GetStrings(r, "objectClass").ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (classes.Contains("user") && !classes.Contains("computer")) return (DirectoryServicesUserMapper.MapUser(r), string.Empty, string.Empty);
        if (classes.Contains("computer")) return (null, AdProperty.GetString(r, "name", AdProperty.GetString(r, "cn", memberDn)), string.Empty);
        if (classes.Contains("group")) return (null, string.Empty, AdProperty.GetString(r, "cn", AdProperty.GetString(r, "name", memberDn)));

        return (null, string.Empty, string.Empty);
    }

    private string ResolveGroupDistinguishedName(string groupName)
    {
        if (LooksLikeDistinguishedName(groupName)) return groupName;

        var candidates = SearchGroups(groupName);
        var exactMatch = candidates.FirstOrDefault(g => string.Equals(g.Name, groupName, StringComparison.OrdinalIgnoreCase));
        return (exactMatch ?? candidates.FirstOrDefault())?.DistinguishedName ?? string.Empty;
    }

    private static bool LooksLikeDistinguishedName(string value)
        => value.Contains('=', StringComparison.Ordinal) && value.Contains(',', StringComparison.Ordinal);

    private static void AddSearchUserProperties(DirectorySearcher ds)
        => ds.PropertiesToLoad.AddRange(new[] { "samAccountName", "displayName", "name", "sn", "givenName", "mail", "department", "title", "distinguishedName", "lastLogonTimestamp", "accountExpires", "userAccountControl" });

    private static void AddDetailUserProperties(DirectorySearcher ds)
        => ds.PropertiesToLoad.AddRange(new[] { "samAccountName", "displayName", "name", "sn", "givenName", "mail", "department", "title", "distinguishedName", "memberOf", "lastLogonTimestamp", "accountExpires", "userAccountControl" });

    private string BuildComputerSearchFilter(AdComputerSearchCriteria criteria)
    {
        var keyword = EscapeLdap(criteria.Keyword.Trim());
        var filters = new List<string>
        {
            "(objectClass=computer)",
            $"(|(name=*{keyword}*)(dNSHostName=*{keyword}*)(sAMAccountName=*{keyword}*))"
        };
        if (!string.IsNullOrWhiteSpace(criteria.OperatingSystem))
            filters.Add($"(operatingSystem=*{EscapeLdap(criteria.OperatingSystem.Trim())}*)");
        if (criteria.HasDescription == true) filters.Add("(description=*)");
        if (criteria.HasDescription == false) filters.Add("(!(description=*))");
        if (!criteria.IncludeDisabled) filters.Add("(!(userAccountControl:1.2.840.113556.1.4.803:=2))");
        return $"(&{string.Concat(filters)})";
    }

    private static void AddSearchComputerProperties(DirectorySearcher ds)
        => ds.PropertiesToLoad.AddRange(new[] { "name", "sAMAccountName", "dNSHostName", "operatingSystem", "description", "distinguishedName", "userAccountControl", "lastLogonTimestamp", "whenCreated", "whenChanged" });

    private static void AddDetailComputerProperties(DirectorySearcher ds)
        => ds.PropertiesToLoad.AddRange(new[] { "name", "sAMAccountName", "dNSHostName", "operatingSystem", "description", "distinguishedName", "userAccountControl", "lastLogonTimestamp", "whenCreated", "whenChanged", "memberOf" });

    private IEnumerable<string> GetSearchBases()
        => _policy.AllowedTargetOuDns.Count > 0 ? _policy.AllowedTargetOuDns : new[] { GetDefaultNamingContext() };

    private IEnumerable<string> GetComputerSearchBases()
        => _policy.EffectiveComputerOuDns.Count > 0 ? _policy.EffectiveComputerOuDns : new[] { GetDefaultNamingContext() };

    private IEnumerable<string> GetGroupSearchBases()
        => new[] { GetDefaultNamingContext() };

    private bool IsExcluded(string sam)
        => _policy.ExcludedSamAccountNames.Any(x => string.Equals(x, sam, StringComparison.OrdinalIgnoreCase));

    private bool IsComputerExcluded(string name)
        => _policy.ExcludedComputerNames.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>RootDSE への問い合わせは1回だけ行い、以降は結果を再利用する。</summary>
    private string GetDefaultNamingContext()
    {
        if (!string.IsNullOrWhiteSpace(_cachedDefaultNamingContext)) return _cachedDefaultNamingContext;

        using var rootDse = new DirectoryEntry("LDAP://RootDSE");
        var value = rootDse.Properties["defaultNamingContext"]?.Value?.ToString();
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("defaultNamingContext を取得できませんでした。");
        return _cachedDefaultNamingContext = value;
    }

    private static string EscapeLdap(string value) => value.Replace("\\", "\\5c").Replace("*", "\\2a").Replace("(", "\\28").Replace(")", "\\29").Replace("\0", "\\00");
}
