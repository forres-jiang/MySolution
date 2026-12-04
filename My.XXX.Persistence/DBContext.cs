using LinqToDB;
using LinqToDB.Data;
using My.XXX.Persistence.PersistenceModels;

namespace My.XXX.Persistence;

public partial class DBContext : DataConnection
{
    public DBContext(DataOptions<DBContext> dataOption) : base(dataOption.Options) { }
    /// <summary>
    /// 
    /// </summary>
    internal ITable<Menus> Menus => this.GetTable<Menus>();

}
