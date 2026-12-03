using System;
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
    public class ProductDAL : BaseDAL<tblProduct>, IProductDAL
    {
        public ProductDAL(TradingCompanyContext context) : base(context) { }

        public ProductDTO Create(ProductDTO product)
        {
            var entity = new tblProduct
            {
                ProductName = product.ProductName,
                PurchasePrice = product.PurchasePrice,
                SellingPrice = product.SellingPrice,
                CategoryId = product.CategoryId,
                IsBlocked = product.IsBlocked
            };
            return ToDto(AddEntity(entity));
        }

        public List<ProductDTO> GetAll()
        {
            return GetAllEntities().Select(ToDto).ToList();
        }

        public ProductDTO? GetById(int id)
        {
            var entity = FindEntity(id);
            return entity == null ? null : ToDto(entity);
        }

        public bool Update(ProductDTO product)
        {
            var entity = FindEntity(product.ProductId);
            if (entity == null) return false;

            entity.ProductName = product.ProductName;
            entity.PurchasePrice = product.PurchasePrice;
            entity.SellingPrice = product.SellingPrice;
            entity.CategoryId = product.CategoryId;
            entity.IsBlocked = product.IsBlocked;
            entity.RowUpdateTime = DateTime.Now;
            SaveChanges();
            return true;
        }

        public bool Delete(int id)
        {
            return DeleteEntity(id);
        }

        public async Task<List<ProductDTO>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var entities = await GetAllEntitiesAsync(cancellationToken).ConfigureAwait(false);
            return entities.Select(ToDto).ToList();
        }

        public async Task<ProductDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await Table
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.ProductId == id, cancellationToken)
                .ConfigureAwait(false);

            return entity == null ? null : ToDto(entity);
        }

        public async Task<ProductDTO> CreateAsync(ProductDTO product, CancellationToken cancellationToken = default)
        {
            var entity = new tblProduct
            {
                ProductName = product.ProductName,
                PurchasePrice = product.PurchasePrice,
                SellingPrice = product.SellingPrice,
                CategoryId = product.CategoryId,
                IsBlocked = product.IsBlocked
            };
            return ToDto(await AddEntityAsync(entity, cancellationToken).ConfigureAwait(false));
        }

        public async Task<bool> UpdateAsync(ProductDTO product, CancellationToken cancellationToken = default)
        {
            var entity = await FindEntityAsync(product.ProductId, cancellationToken).ConfigureAwait(false);
            if (entity == null) return false;

            entity.ProductName = product.ProductName;
            entity.PurchasePrice = product.PurchasePrice;
            entity.SellingPrice = product.SellingPrice;
            entity.CategoryId = product.CategoryId;
            entity.IsBlocked = product.IsBlocked;
            entity.RowUpdateTime = DateTime.Now;
            await SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            return await DeleteEntityAsync(id, cancellationToken).ConfigureAwait(false);
        }

        private static ProductDTO ToDto(tblProduct entity)
        {
            return new ProductDTO
            {
                ProductId = entity.ProductId,
                ProductName = entity.ProductName,
                PurchasePrice = entity.PurchasePrice,
                SellingPrice = entity.SellingPrice,
                CategoryId = entity.CategoryId,
                IsBlocked = entity.IsBlocked,
                RowInsertTime = entity.RowInsertTime,
                RowUpdateTime = entity.RowUpdateTime
            };
        }
    }
}