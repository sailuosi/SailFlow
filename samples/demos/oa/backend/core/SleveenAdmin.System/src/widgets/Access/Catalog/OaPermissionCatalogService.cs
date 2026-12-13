using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.System.Bootstrap.Constants;
using SleveenAdmin.System.Menu.DBLayer;

namespace SleveenAdmin.System.Access.Catalog;

[Scoped]
public sealed class OaPermissionCatalogService(MooRepository<SysMenu> menus)
{
    public IReadOnlyList<OaPermissionCatalogItem> List()
    {
        var rows = menus.Repo.GetList(m =>
                m.Permission != null &&
                (m.Type == MenuTypes.Button || m.Type == MenuTypes.Menu))
            .Where(m => !string.IsNullOrWhiteSpace(m.Permission))
            .GroupBy(m => m.Permission!.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var first = g.OrderBy(x => x.Type).ThenBy(x => x.OrderNo).First();
                return new OaPermissionCatalogItem
                {
                    Code = g.Key,
                    Title = first.Title,
                    MenuType = first.Type,
                    MenuName = first.Name,
                    MenuPath = first.Path,
                    Sources = g.Select(x => x.Title).Distinct().ToList()
                };
            })
            .OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return rows;
    }
}

public sealed class OaPermissionCatalogItem
{
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int MenuType { get; set; }
    public string MenuName { get; set; } = "";
    public string? MenuPath { get; set; }
    public List<string> Sources { get; set; } = [];
}
