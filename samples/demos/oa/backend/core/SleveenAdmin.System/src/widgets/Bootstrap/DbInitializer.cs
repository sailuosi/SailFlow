using SleveenAdmin.Foundation.Bootstrap;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Foundation.Options;
using SleveenAdmin.Foundation.Security;
using SleveenAdmin.System.Bootstrap.Constants;
using SleveenAdmin.System.Bootstrap.Seed;
using SleveenAdmin.System.AuthBag.DBLayer;
using SleveenAdmin.System.Auth.DBLayer;
using SleveenAdmin.System.Config.DBLayer;
using SleveenAdmin.System.Dict.DBLayer;
using SleveenAdmin.System.File.DBLayer;
using SleveenAdmin.System.Menu.DBLayer;
using SleveenAdmin.System.Notice.DBLayer;
using SleveenAdmin.System.Hr.DBLayer;
using SleveenAdmin.System.Org.DBLayer;
using SleveenAdmin.System.Access.Constraint;
using SleveenAdmin.System.Access.Field;
using SleveenAdmin.System.Access.Policy;
using SleveenAdmin.System.SysPost.DBLayer;
using SleveenAdmin.System.Tenant.DBLayer;
using SleveenAdmin.System.User.DBLayer;
using mooSQL.data;
using mooSQL.data.model;

namespace SleveenAdmin.System.Bootstrap;

[Scoped]
public sealed class DbInitializer : IDbDomainInitializer
{
    public string Key => "system";

    private static readonly Type[] EntityTypes =
    [
        typeof(SysUser),
        typeof(SysMenu),
        typeof(SysOrg),
        typeof(SysDictType),
        typeof(SysDictData),
        typeof(SysConfig),
        typeof(SysFile),
        typeof(SysRefreshToken),
        typeof(SysTenant),
        typeof(SysNotice),
        typeof(SysNoticeUser),
        typeof(AuthDutyItem),
        typeof(AuthGoodsBag),
        typeof(AuthGoodsItem),
        typeof(AuthVisitorBag),
        typeof(AuthVisitorItem),
        typeof(AuthWordBag),
        typeof(AuthWordItem),
        typeof(AuthWordDefine),
        typeof(HROrganize),
        typeof(SysPostEntity),
        typeof(SysPostType),
        typeof(SysPostScope),
        typeof(SysPostTypeRole),
        typeof(SysPostTypeChild),
        typeof(OaAccessPolicyEntity),
        typeof(OaConstraintRuleEntity),
        typeof(OaConstraintRuleItemEntity),
        typeof(OaFieldSecurityRuleEntity)
    ];

    private readonly DBInsCash _cash;

    public DbInitializer(DBInsCash cash) => _cash = cash;

    public Task<string> InitializeAsync(DbInitDomainOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        cancellationToken.ThrowIfCancellationRequested();
        if (!options.Enabled)
            return Task.FromResult("system: skipped (disabled)");

        var db = _cash.getInstance(MooSqlSetup.DefaultPosition);
        var executor = new DBExecutor(db);
        executor.ExeQueryScalar<int>(new SQLCmd(db.dialect.sentence.getPingSQL(), new Paras()));

        DbTableInit.EnsureEntities(db, EntityTypes, options.Incremental);
        if (options.Seed)
        {
            SeedIfEmpty(db);
            EnsureOrgAndUsersFromCatalog(db);
            EnsureHrOrganizeFromCatalog(db);
            EnsureMenusFromCatalog(db, options.SeedUpdate);
            EnsureDefaultTenant(db);
            EnsureAccessPolicySeeds(db);
            return Task.FromResult($"system: tables ensured (incremental={options.Incremental}), seeded");
        }

        return Task.FromResult($"system: tables ensured (incremental={options.Incremental})");
    }

    /// <summary>幂等补种访问策略 LogOnly 模板（编码已存在则跳过）。</summary>
    static void EnsureAccessPolicySeeds(DBInstance db)
    {
        var repo = db.useRepo<OaAccessPolicyEntity>();
        void AddIfMissing(OaAccessPolicyEntity row)
        {
            if (repo.GetList(x => x.Code == row.Code).Count > 0) return;
            repo.Insert(row);
        }

        var now = DateTime.Now;
        AddIfMissing(new OaAccessPolicyEntity
        {
            Id = Guid.Parse("00000000-0000-0000-0000-00000000A001"),
            Code = "preset.off-hours",
            Name = "非工作时段（只记录）",
            Priority = 100,
            Action = OaAccessPolicyActions.LogOnly,
            Status = OaAccessPolicyStatuses.Active,
            ConditionGroupsJson =
                """[{"conditions":[{"attr":"environment.weekday","op":"in","value":"6,7"}]},{"conditions":[{"attr":"environment.hour","op":"not_in","value":"8,9,10,11,12,13,14,15,16,17,18,19"}]}]""",
            Remark = "周末或非 8–19 点；种子 LogOnly",
            CreateTime = now
        });
        AddIfMissing(new OaAccessPolicyEntity
        {
            Id = Guid.Parse("00000000-0000-0000-0000-00000000A002"),
            Code = "preset.ip-blacklist-doc",
            Name = "文档保留网段黑名单（停用）",
            Priority = 10,
            Action = OaAccessPolicyActions.Deny,
            Status = OaAccessPolicyStatuses.Disabled,
            ConditionGroupsJson =
                """[{"conditions":[{"attr":"environment.ip","op":"in_cidr","value":"203.0.113.0/24"}]}]""",
            Remark = "占位网段，启用前请替换",
            CreateTime = now
        });
    }

    private static void SeedIfEmpty(DBInstance db)
    {
        var userRepo = db.useRepo<SysUser>();
        if (userRepo.Count(_ => true) > 0)
            return;

        var now = DateTime.Now;
        var admin = new SysUser
        {
            Id = SeedIds.SuperAdminUserId,
            Account = "admin",
            Password = PasswordHasher.Hash(OrgUserSeedCatalog.DefaultPassword),
            RealName = "超级管理员",
            Status = UserStatus.Enabled,
            OrgId = SeedIds.RootOrgId,
            TenantId = SeedIds.DefaultTenantId,
            CreateTime = now
        };

        var work = db.useWork();
        work.Insert(admin);
        work.Insert(OrgUserSeedCatalog.CreateCompany(now));
        work.Commit();
    }

    /// <summary>
    /// 幂等补种演示组织与人员：公司（根）+ 开发部/客服部 + 部门人员（不覆盖已有行）。
    /// 已有「根组织」会同步改名为 XX科技公司。
    /// </summary>
    private static void EnsureOrgAndUsersFromCatalog(DBInstance db)
    {
        var orgRepo = db.useRepo<SysOrg>();
        var userRepo = db.useRepo<SysUser>();
        var now = DateTime.Now;
        var work = db.useWork();
        var dirty = false;

        var root = orgRepo.GetById(SeedIds.RootOrgId);
        if (root is null)
        {
            work.Insert(OrgUserSeedCatalog.CreateCompany(now));
            dirty = true;
        }
        else if (root.Name is "根组织" or "ROOT" ||
                 string.IsNullOrWhiteSpace(root.ClassCode))
        {
            root.Name = OrgUserSeedCatalog.CompanyName;
            root.Code = OrgUserSeedCatalog.CompanyCode;
            root.ClassCode = OrgUserSeedCatalog.CompanyClassCode;
            orgRepo.Update(root);
        }

        foreach (var dept in OrgUserSeedCatalog.CreateDepartments(now))
        {
            if (orgRepo.Exist(dept.Id))
                continue;
            work.Insert(dept);
            dirty = true;
        }

        foreach (var (id, account, realName, orgId) in OrgUserSeedCatalog.DemoUsers)
        {
            if (userRepo.Exist(id))
                continue;
            work.Insert(OrgUserSeedCatalog.CreateDemoUser(
                id,
                account,
                realName,
                orgId,
                PasswordHasher.Hash(OrgUserSeedCatalog.DefaultPassword),
                now));
            dirty = true;
        }

        if (dirty)
            work.Commit();
    }

    /// <summary>幂等补种行政组织 HR_Organize（与演示公司/部门同 Id，供岗位 OrgSrc=1）。</summary>
    private static void EnsureHrOrganizeFromCatalog(DBInstance db)
    {
        var repo = db.useRepo<HROrganize>();
        var now = DateTime.Now;
        var work = db.useWork();
        var dirty = false;

        void Upsert(Guid id, Guid? parent, string name, string code, string classCode, int idx, int lv, bool leaf)
        {
            if (repo.Exist(id)) return;
            work.Insert(new HROrganize
            {
                HR_OrganizeOID = id,
                SYS_Created = now,
                SYS_Deleted = false,
                O_OrgNo = code,
                O_OrgName = name,
                O_OrgCode = code,
                O_ClassCode = classCode,
                O_Active = true,
                O_Idx = idx,
                O_Lv = lv,
                O_Leaf = leaf,
                HR_Parent_FK = parent
            });
            dirty = true;
        }

        Upsert(SeedIds.RootOrgId, null, OrgUserSeedCatalog.CompanyName, OrgUserSeedCatalog.CompanyCode,
            OrgUserSeedCatalog.CompanyClassCode, 1, 1, false);
        Upsert(SeedIds.OrgDevDeptId, SeedIds.RootOrgId, "XX开发部", "XX_DEV", "001001", 1, 2, true);
        Upsert(SeedIds.OrgCsDeptId, SeedIds.RootOrgId, "XX客服部", "XX_CS", "001002", 2, 2, true);

        if (dirty)
            work.Commit();
    }

    /// <summary>
    /// 按 <see cref="MenuSeedCatalog"/> 幂等补种缺失菜单（父先子后）。
    /// 默认仅插入不存在的 Id；<paramref name="updateExisting"/> 为 true 时才同步已有行的 Path/Component/Title 等。
    /// </summary>
    private static void EnsureMenusFromCatalog(DBInstance db, bool updateExisting = false)
    {
        var menuRepo = db.useRepo<SysMenu>();
        var missing = MenuSeedCatalog.All.Where(m => !menuRepo.Exist(m.Id)).ToList();
        var work = db.useWork();
        var dirty = false;

        if (missing.Count > 0)
        {
            var byId = missing.ToDictionary(m => m.Id);
            var ordered = new List<SysMenu>(missing.Count);
            var visiting = new HashSet<Guid>();

            void Visit(SysMenu menu)
            {
                if (!visiting.Add(menu.Id))
                    return;
                if (menu.Pid is Guid pid && byId.TryGetValue(pid, out var parent))
                    Visit(parent);
                ordered.Add(menu);
            }

            foreach (var menu in missing)
                Visit(menu);

            foreach (var menu in ordered)
                work.Insert(menu);
            dirty = true;
        }

        if (updateExisting)
        {
            foreach (var seed in MenuSeedCatalog.All)
            {
                if (missing.Any(m => m.Id == seed.Id))
                    continue;
                var row = menuRepo.GetById(seed.Id);
                if (row is null)
                    continue;
                if (row.Path == seed.Path
                    && row.Component == seed.Component
                    && row.Title == seed.Title
                    && row.Redirect == seed.Redirect
                    && row.Name == seed.Name
                    && row.OrderNo == seed.OrderNo
                    && row.Icon == seed.Icon
                    && row.Pid == seed.Pid
                    && row.Type == seed.Type)
                    continue;
                row.Path = seed.Path;
                row.Component = seed.Component;
                row.Title = seed.Title;
                row.Redirect = seed.Redirect;
                row.Name = seed.Name;
                row.OrderNo = seed.OrderNo;
                row.Icon = seed.Icon;
                row.Pid = seed.Pid;
                row.Type = seed.Type;
                work.Update(row);
                dirty = true;
            }
        }

        if (dirty)
            work.Commit();
    }

    private static void EnsureDefaultTenant(DBInstance db)
    {
        var tenantRepo = db.useRepo<SysTenant>();
        if (tenantRepo.Exist(SeedIds.DefaultTenantId))
            return;

        tenantRepo.Insert(new SysTenant
        {
            Id = SeedIds.DefaultTenantId,
            Name = "默认租户",
            Code = "default",
            Status = 1,
            Remark = "系统默认租户",
            CreateTime = DateTime.Now
        });
    }
}
