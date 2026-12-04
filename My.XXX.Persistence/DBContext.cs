using My.XXX.Persistence.PersistenceModels;
using LinqToDB.Data;
using LinqToDB;

namespace My.XXX.Persistence;

public partial class DBContext : DataConnection
{
    public DBContext(DataOptions<DBContext> dataOption) : base(dataOption.Options) { }
    /// <summary>
    /// 
    /// </summary>
    internal ITable<Menus> Menus => this.GetTable<Menus>();

    /// <summary>
    /// 
    /// </summary>
    internal ITable<RoleMenu> RoleMenu => this.GetTable<RoleMenu>();
}