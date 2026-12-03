using StoreBL.Exceptions;
using StoreBL.Users;
using StoreDAL.EF.Interfaces;
using StoreDTO;

namespace StoreBL.Products
{
    public class ProductService : IProductService
    {
        public const int NameMaxLength = 50;
        public const decimal MaxPrice = 99_999_999.99m;   

        private readonly IProductDAL _productDal;
        private readonly ICategoryDAL _categoryDal;
        private readonly IPriceHistoryDAL _priceHistoryDal;
        private readonly ICurrentUser _currentUser;

        public ProductService(IProductDAL productDal, ICategoryDAL categoryDal,
                              IPriceHistoryDAL priceHistoryDal, ICurrentUser currentUser)
        {
            _productDal = productDal;
            _categoryDal = categoryDal;
            _priceHistoryDal = priceHistoryDal;
            _currentUser = currentUser;
        }

        public List<ProductDTO> GetAll()
        {
            return Search(null, null);
        }

        public ProductDTO? GetById(int productId)
        {
            EnsureProductManager();
            return _productDal.GetById(productId);
        }

        public List<ProductDTO> Search(string? text, int? categoryId)
        {
            EnsureProductManager();

            return Filter(_productDal.GetAll(), text, categoryId);
        }

        private static List<ProductDTO> Filter(IEnumerable<ProductDTO> query, string? text, int? categoryId)
        {
            if (categoryId != null)
                query = query.Where(p => p.CategoryId == categoryId);

            var search = text?.Trim();
            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.ProductName.Contains(search, StringComparison.CurrentCultureIgnoreCase));

            return query
                .OrderBy(p => p.ProductName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public ProductDTO Create(ProductDTO product)
        {
            EnsureProductManager();

            var normalized = Normalize(product);
            normalized.ProductId = 0;
            normalized.IsBlocked = false;        
            Validate(normalized);

            return _productDal.Create(normalized);
        }

        public bool Update(ProductDTO product)
        {
            EnsureProductManager();

            var existing = _productDal.GetById(product.ProductId);
            if (existing == null) return false;

            var normalized = Normalize(product);
            normalized.IsBlocked = existing.IsBlocked;
            Validate(normalized);

            if (!_productDal.Update(normalized)) return false;

            if (existing.PurchasePrice != normalized.PurchasePrice ||
                existing.SellingPrice != normalized.SellingPrice)
            {
                _priceHistoryDal.Create(new PriceHistoryDTO
                {
                    ProductId = existing.ProductId,
                    OldPurchasePrice = existing.PurchasePrice,
                    NewPurchasePrice = normalized.PurchasePrice,
                    OldSellingPrice = existing.SellingPrice,
                    NewSellingPrice = normalized.SellingPrice
                });
            }

            return true;
        }

        public bool Delete(int productId)
        {
            EnsureProductManager();

            var product = _productDal.GetById(productId);
            if (product == null) return false;

            EnsureBlocked(product);

            foreach (var record in _priceHistoryDal.GetAll().Where(h => h.ProductId == productId))
            {
                _priceHistoryDal.Delete(record.PriceHistoryId);
            }

            return _productDal.Delete(productId);
        }

        public bool Block(int productId)
        {
            EnsureProductManager();

            var product = _productDal.GetById(productId);
            if (product == null) return false;

            product.IsBlocked = true;
            return _productDal.Update(product);
        }

        public bool Unblock(int productId)
        {
            EnsureProductManager();

            var product = _productDal.GetById(productId);
            if (product == null) return false;

            EnsureCategoryActive(_categoryDal.GetById(product.CategoryId));

            product.IsBlocked = false;
            return _productDal.Update(product);
        }

        public List<PriceHistoryDTO> GetPriceHistory(int productId)
        {
            EnsureProductManager();

            return _priceHistoryDal.GetAll()
                .Where(h => h.ProductId == productId)
                .OrderByDescending(h => h.RowInsertTime)
                .ToList();
        }


        public async Task<ProductDTO?> GetByIdAsync(int productId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();
            return await _productDal.GetByIdAsync(productId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<ProductDTO>> SearchAsync(string? text, int? categoryId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();
            return Filter(await _productDal.GetAllAsync(cancellationToken).ConfigureAwait(false), text, categoryId);
        }

        public async Task<ProductDTO> CreateAsync(ProductDTO product, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var normalized = Normalize(product);
            normalized.ProductId = 0;
            normalized.IsBlocked = false;
            await ValidateAsync(normalized, cancellationToken).ConfigureAwait(false);

            return await _productDal.CreateAsync(normalized, cancellationToken).ConfigureAwait(false);
        }

        public async Task<bool> UpdateAsync(ProductDTO product, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var existing = await _productDal.GetByIdAsync(product.ProductId, cancellationToken).ConfigureAwait(false);
            if (existing == null) return false;

            var normalized = Normalize(product);
            normalized.IsBlocked = existing.IsBlocked;
            await ValidateAsync(normalized, cancellationToken).ConfigureAwait(false);

            if (!await _productDal.UpdateAsync(normalized, cancellationToken).ConfigureAwait(false)) return false;

            if (existing.PurchasePrice != normalized.PurchasePrice ||
                existing.SellingPrice != normalized.SellingPrice)
            {
                await _priceHistoryDal.CreateAsync(new PriceHistoryDTO
                {
                    ProductId = existing.ProductId,
                    OldPurchasePrice = existing.PurchasePrice,
                    NewPurchasePrice = normalized.PurchasePrice,
                    OldSellingPrice = existing.SellingPrice,
                    NewSellingPrice = normalized.SellingPrice
                }, CancellationToken.None).ConfigureAwait(false);
            }

            return true;
        }

        public async Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var product = await _productDal.GetByIdAsync(productId, cancellationToken).ConfigureAwait(false);
            if (product == null) return false;

            EnsureBlocked(product);

            var history = await _priceHistoryDal.GetAllAsync(cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var record in history.Where(h => h.ProductId == productId))
            {
                await _priceHistoryDal.DeleteAsync(record.PriceHistoryId, CancellationToken.None).ConfigureAwait(false);
            }

            return await _productDal.DeleteAsync(productId, CancellationToken.None).ConfigureAwait(false);
        }

        public async Task<bool> BlockAsync(int productId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var product = await _productDal.GetByIdAsync(productId, cancellationToken).ConfigureAwait(false);
            if (product == null) return false;

            product.IsBlocked = true;
            return await _productDal.UpdateAsync(product, cancellationToken).ConfigureAwait(false);
        }

        public async Task<bool> UnblockAsync(int productId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var product = await _productDal.GetByIdAsync(productId, cancellationToken).ConfigureAwait(false);
            if (product == null) return false;

            EnsureCategoryActive(await _categoryDal.GetByIdAsync(product.CategoryId, cancellationToken).ConfigureAwait(false));

            product.IsBlocked = false;
            return await _productDal.UpdateAsync(product, cancellationToken).ConfigureAwait(false);
        }

        public async Task<List<PriceHistoryDTO>> GetPriceHistoryAsync(int productId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var history = await _priceHistoryDal.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return history
                .Where(h => h.ProductId == productId)
                .OrderByDescending(h => h.RowInsertTime)
                .ToList();
        }

        public async Task<bool> IsDuplicateAsync(ProductDTO product, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var products = await _productDal.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return IsDuplicate(Normalize(product), products);
        }

        private static void EnsureBlocked(ProductDTO product)
        {
            if (!product.IsBlocked)
            {
                throw new BusinessRuleException("Спочатку заблокуйте товар, а потім видаляйте.");
            }
        }

        private static void EnsureCategoryActive(CategoryDTO? category)
        {
            if (category == null || category.IsDeleted)
            {
                throw new BusinessRuleException(
                    "Категорію товару позначено на видалення. Спочатку відновіть категорію.");
            }
        }

        private void EnsureProductManager()
        {
            if (!_currentUser.IsProductManager)
            {
                throw new BusinessRuleException("Доступ дозволено лише менеджеру товарів.");
            }
        }

        private static ProductDTO Normalize(ProductDTO product)
        {
            return new ProductDTO
            {
                ProductId = product.ProductId,
                ProductName = (product.ProductName ?? string.Empty).Trim(),
                PurchasePrice = Math.Round(product.PurchasePrice, 2),
                SellingPrice = Math.Round(product.SellingPrice, 2),
                CategoryId = product.CategoryId,
                IsBlocked = product.IsBlocked,
                RowInsertTime = product.RowInsertTime,
                RowUpdateTime = product.RowUpdateTime
            };
        }

        private void Validate(ProductDTO product)
        {
            var errors = ValidateFields(product, _categoryDal.GetById(product.CategoryId));

            if (errors.Count == 0 && IsDuplicate(product, _productDal.GetAll()))
                errors.Add(DuplicateMessage(product));

            if (errors.Count > 0)
                throw new BusinessRuleException(errors);
        }

        private async Task ValidateAsync(ProductDTO product, CancellationToken cancellationToken)
        {
            var category = await _categoryDal.GetByIdAsync(product.CategoryId, cancellationToken).ConfigureAwait(false);
            var errors = ValidateFields(product, category);

            if (errors.Count == 0 && await IsDuplicateAsync(product, cancellationToken).ConfigureAwait(false))
                errors.Add(DuplicateMessage(product));

            if (errors.Count > 0)
                throw new BusinessRuleException(errors);
        }

        private static string DuplicateMessage(ProductDTO product) => $"Товар \"{product.ProductName}\" вже є в цій категорії.";

        private static List<string> ValidateFields(ProductDTO product, CategoryDTO? category)
        {
            var errors = new List<string>();

            if (product.ProductName.Length == 0)
                errors.Add("Назва товару обов'язкова.");
            else if (product.ProductName.Length > NameMaxLength)
                errors.Add($"Назва товару не може бути довшою за {NameMaxLength} символів.");

            if (product.PurchasePrice < 0 || product.PurchasePrice > MaxPrice)
                errors.Add($"Вхідна ціна має бути в межах 0–{MaxPrice:0.00}.");

            if (product.SellingPrice < 0 || product.SellingPrice > MaxPrice)
                errors.Add($"Ціна продажу має бути в межах 0–{MaxPrice:0.00}.");

            if (category == null)
                errors.Add("Виберіть існуючу категорію.");
            else if (category.IsDeleted)
                errors.Add($"Категорію \"{category.CategoryName}\" позначено на видалення: додавати в неї товари не можна.");

            return errors;
        }

        // Назва унікальна в межах категорії (у різних категоріях може повторюватися)
        private static bool IsDuplicate(ProductDTO product, IEnumerable<ProductDTO> products)
        {
            return products.Any(p =>
                p.ProductId != product.ProductId &&
                p.CategoryId == product.CategoryId &&
                string.Equals(p.ProductName, product.ProductName, StringComparison.CurrentCultureIgnoreCase));
        }
    }
}