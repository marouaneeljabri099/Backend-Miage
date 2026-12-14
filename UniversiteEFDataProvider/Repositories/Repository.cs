using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UniversiteDomain.DataAdapters;
using UniversiteEFDataProvider.Data;

namespace UniversiteEFDataProvider.Repositories;

public abstract class Repository<T>(UniversiteDbContext context) : IRepository<T> where T : class
{
    protected UniversiteDbContext Context { get; } = context ?? throw new ArgumentNullException(nameof(context));
    protected DbSet<T> Entities => Context.Set<T>();

    public async Task<T> CreateAsync(T entity)
    {
        var entry = await Entities.AddAsync(entity);
        await SaveChangesAsync();
        return entry.Entity;
    }

    public async Task UpdateAsync(T entity)
    {
        Entities.Update(entity);
        await SaveChangesAsync();
    }

    public async Task DeleteAsync(long id)
    {
        var entity = await FindAsync(id);
        if (entity is not null) await DeleteAsync(entity);
    }

    public async Task DeleteAsync(T entity)
    {
        Entities.Remove(entity);
        await SaveChangesAsync();
    }

    public virtual async Task<T?> FindAsync(long id) => await Entities.FindAsync(id);

    public virtual async Task<T?> FindAsync(params object[] keyValues) =>
        await Entities.FindAsync(keyValues);

    public Task<List<T>> FindByConditionAsync(Expression<Func<T, bool>> condition) =>
        Entities.Where(condition).ToListAsync();

    public Task<List<T>> FindAllAsync() => Entities.ToListAsync();

    public Task SaveChangesAsync() => Context.SaveChangesAsync();
}
