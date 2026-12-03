using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using StoreDAL.EF.Data;

namespace StoreDAL.EF.DAL
{
   
    public abstract class BaseDAL<TEntity> where TEntity : class
    {
        protected readonly TradingCompanyContext _context;

        protected BaseDAL(TradingCompanyContext context)
        {
            _context = context;
        }


        protected DbSet<TEntity> Table => _context.Set<TEntity>();

        protected TEntity AddEntity(TEntity entity)
        {
            Table.Add(entity);
            _context.SaveChanges();
            return entity;
        }

        protected List<TEntity> GetAllEntities()
        {
            return Table.AsNoTracking().ToList();
        }

        protected TEntity? FindEntity(int id)
        {
            return Table.Find(id);
        }

        protected void SaveChanges()
        {
            _context.SaveChanges();
        }

        protected bool DeleteEntity(int id)
        {
            var entity = Table.Find(id);
            if (entity == null) return false;

            Table.Remove(entity);
            _context.SaveChanges();
            return true;
        }

        protected async Task<TEntity> AddEntityAsync(TEntity entity, CancellationToken cancellationToken)
        {
            Table.Add(entity);
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return entity;
        }

        protected async Task<List<TEntity>> GetAllEntitiesAsync(CancellationToken cancellationToken)
        {
            return await Table.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
        }

        protected async Task<TEntity?> FindEntityAsync(int id, CancellationToken cancellationToken)
        {
            return await Table.FindAsync([id], cancellationToken).ConfigureAwait(false);
        }

        protected async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        protected async Task<bool> DeleteEntityAsync(int id, CancellationToken cancellationToken)
        {
            var entity = await FindEntityAsync(id, cancellationToken).ConfigureAwait(false);
            if (entity == null) return false;

            Table.Remove(entity);
            await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
    }
}