using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using StoreDAL.EF.Data;
using StoreDAL.EF.Entities;
using StoreDAL.EF.Interfaces;
using StoreDTO;

namespace StoreDAL.EF.DAL
{
    public class CategoryDAL : BaseDAL<tblCategory>, ICategoryDAL
    {
        public CategoryDAL(TradingCompanyContext context) : base(context) { }

        public CategoryDTO Create(CategoryDTO category)
        {
            var entity = new tblCategory
            {
                CategoryName = category.CategoryName,
                IsDeleted = category.IsDeleted,
                Description = category.Description
            };
            return ToDto(AddEntity(entity));
        }

        public List<CategoryDTO> GetAll()
        {
            return GetAllEntities().Select(ToDto).ToList();
        }

        public CategoryDTO? GetById(int id)
        {
            var entity = FindEntity(id);
            return entity == null ? null : ToDto(entity);
        }

        public bool Update(CategoryDTO category)
        {
            var entity = FindEntity(category.CategoryId);
            if (entity == null) return false;

            entity.CategoryName = category.CategoryName;
            entity.IsDeleted = category.IsDeleted;
            entity.Description = category.Description;
            SaveChanges();
            return true;
        }

        public bool Delete(int id)
        {
            return DeleteEntity(id);
        }


        public async Task<List<CategoryDTO>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var entities = await GetAllEntitiesAsync(cancellationToken).ConfigureAwait(false);
            return entities.Select(ToDto).ToList();
        }

        public async Task<CategoryDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await Table
                .AsNoTracking()
                .SingleOrDefaultAsync(c => c.CategoryId == id, cancellationToken)
                .ConfigureAwait(false);

            return entity == null ? null : ToDto(entity);
        }

        public async Task<CategoryDTO> CreateAsync(CategoryDTO category, CancellationToken cancellationToken = default)
        {
            var entity = new tblCategory
            {
                CategoryName = category.CategoryName,
                IsDeleted = category.IsDeleted,
                Description = category.Description
            };
            return ToDto(await AddEntityAsync(entity, cancellationToken).ConfigureAwait(false));
        }

        public async Task<bool> UpdateAsync(CategoryDTO category, CancellationToken cancellationToken = default)
        {
            var entity = await FindEntityAsync(category.CategoryId, cancellationToken).ConfigureAwait(false);
            if (entity == null) return false;

            entity.CategoryName = category.CategoryName;
            entity.IsDeleted = category.IsDeleted;
            entity.Description = category.Description;
            await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            return await DeleteEntityAsync(id, cancellationToken).ConfigureAwait(false);
        }

        private static CategoryDTO ToDto(tblCategory entity)
        {
            return new CategoryDTO
            {
                CategoryId = entity.CategoryId,
                CategoryName = entity.CategoryName,
                IsDeleted = entity.IsDeleted,
                Description = entity.Description,
                RowInsertTime = entity.RowInsertTime
            };
        }
    }
}