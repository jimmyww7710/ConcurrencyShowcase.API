using Microsoft.EntityFrameworkCore;
using ConcurrencyShowcase.API.Entities;

namespace ConcurrencyShowcase.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
}