using Microsoft.EntityFrameworkCore;

namespace Matsuda.Models;

public class AppDataContext : DbContext
{
    public DbSet<Folha> Folhas { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite("Data Source=Rodrigo_Matsuda.db");
    }
}