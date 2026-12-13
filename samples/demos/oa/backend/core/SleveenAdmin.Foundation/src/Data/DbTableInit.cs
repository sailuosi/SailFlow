using mooSQL.data;
using mooSQL.data.model;

namespace SleveenAdmin.Foundation.Data;

/// <summary>业务/宿主表结构初始化：增量（缺列补齐）或仅建缺失表。</summary>
public static class DbTableInit
{
    public static void EnsureEntities(DBInstance db, Type[] entityTypes, bool incremental)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(entityTypes);
        if (entityTypes.Length == 0)
            return;

        if (incremental)
        {
            db.useDDL().doInitTable(new DMLOption(), entityTypes);
            return;
        }

        var ddl = db.useDDL();
        var creator = db.useSQL().useDBInit().autoMode();
        foreach (var type in entityTypes)
        {
            var info = ddl.loadEntityInfo(type);
            creator.CreateTable(info, "createAuto");
        }
    }
}
