using StoreBL.Exceptions;
using StoreBL.Users;
using StoreDAL.EF.Interfaces;
using StoreDTO;

namespace StoreBL.Categories
{
    public class CategoryService : ICategoryService
    {
        public const int NameMaxLength = 50;
        public const int DescriptionMaxLength = 500;

        private readonly ICategoryDAL _categoryDal;
        private readonly IProductDAL _productDal;
        private readonly ICurrentUser _currentUser;

        public CategoryService(ICategoryDAL categoryDal, IProductDAL productDal, ICurrentUser currentUser)
        {
            _categoryDal = categoryDal;
            _productDal = productDal;
            _currentUser = currentUser;
        }

        public List<CategoryDTO> GetAll()
        {
            EnsureProductManager();
            return _categoryDal.GetAll()
                .OrderBy(c => c.CategoryName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public CategoryDTO? GetById(int categoryId)
        {
            EnsureProductManager();
            return _categoryDal.GetById(categoryId);
        }

        public CategoryDTO Create(CategoryDTO category)
        {
            EnsureProductManager();

            var normalized = Normalize(category);
            normalized.CategoryId = 0;
            normalized.IsDeleted = false;     
            Validate(normalized);

            return _categoryDal.Create(normalized);
        }

        public bool Update(CategoryDTO category)
        {
            EnsureProductManager();

            var existing = _categoryDal.GetById(category.CategoryId);
            if (existing == null) return false;

            var normalized = Normalize(category);
            normalized.IsDeleted = existing.IsDeleted;
            Validate(normalized);

            return _categoryDal.Update(normalized);
        }

        public bool Delete(int categoryId)
        {
            EnsureProductManager();

            var category = _categoryDal.GetById(categoryId);
            if (category == null) return false;

            var productsCount = _productDal.GetAll().Count(p => p.CategoryId == categoryId);
            EnsureEmpty(productsCount);

            return _categoryDal.Delete(categoryId);
        }

        public bool MarkDeleted(int categoryId)
        {
            EnsureProductManager();

            var category = _categoryDal.GetById(categoryId);
            if (category == null) return false;

            category.IsDeleted = true;
            _categoryDal.Update(category);

            // усі товари видаленої категорії блокуються
            var products = _productDal.GetAll()
                .Where(p => p.CategoryId == categoryId && !p.IsBlocked);

            foreach (var product in products)
            {
                product.IsBlocked = true;
                _productDal.Update(product);
            }

            return true;
        }

        public bool Restore(int categoryId)
        {
            EnsureProductManager();

            var category = _categoryDal.GetById(categoryId);
            if (category == null) return false;

            category.IsDeleted = false;
            return _categoryDal.Update(category); // Товари не розблоковуються(вручну)

        }


        public async Task<List<CategoryDTO>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var categories = await _categoryDal.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return categories
                .OrderBy(c => c.CategoryName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public async Task<CategoryDTO?> GetByIdAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();
            return await _categoryDal.GetByIdAsync(categoryId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<CategoryDTO> CreateAsync(CategoryDTO category, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var normalized = Normalize(category);
            normalized.CategoryId = 0;
            normalized.IsDeleted = false;
            await ValidateAsync(normalized, cancellationToken).ConfigureAwait(false);

            return await _categoryDal.CreateAsync(normalized, cancellationToken).ConfigureAwait(false);
        }

        public async Task<bool> UpdateAsync(CategoryDTO category, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var existing = await _categoryDal.GetByIdAsync(category.CategoryId, cancellationToken).ConfigureAwait(false);
            if (existing == null) return false;

            var normalized = Normalize(category);
            normalized.IsDeleted = existing.IsDeleted;
            await ValidateAsync(normalized, cancellationToken).ConfigureAwait(false);

            return await _categoryDal.UpdateAsync(normalized, cancellationToken).ConfigureAwait(false);
        }

        public async Task<bool> MarkDeletedAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var category = await _categoryDal.GetByIdAsync(categoryId, cancellationToken).ConfigureAwait(false);
            if (category == null) return false;

            var products = await _productDal.GetAllAsync(cancellationToken).ConfigureAwait(false);

            category.IsDeleted = true;
            await _categoryDal.UpdateAsync(category, cancellationToken).ConfigureAwait(false);

            // усі товари видаленої категорії блокуються
            foreach (var product in products.Where(p => p.CategoryId == categoryId && !p.IsBlocked))
            {
                product.IsBlocked = true;
                await _productDal.UpdateAsync(product, CancellationToken.None).ConfigureAwait(false);
            }

            return true;
        }

        public async Task<bool> RestoreAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var category = await _categoryDal.GetByIdAsync(categoryId, cancellationToken).ConfigureAwait(false);
            if (category == null) return false;

            category.IsDeleted = false;
            return await _categoryDal.UpdateAsync(category, cancellationToken).ConfigureAwait(false); // Товари не розблоковуються (вручну)
        }

        public async Task<bool> DeleteAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var category = await _categoryDal.GetByIdAsync(categoryId, cancellationToken).ConfigureAwait(false);
            if (category == null) return false;

            var products = await _productDal.GetAllAsync(cancellationToken).ConfigureAwait(false);
            EnsureEmpty(products.Count(p => p.CategoryId == categoryId));

            return await _categoryDal.DeleteAsync(categoryId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<bool> IsDuplicateAsync(CategoryDTO category, CancellationToken cancellationToken = default)
        {
            EnsureProductManager();

            var categories = await _categoryDal.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return IsDuplicate(Normalize(category), categories);
        }

        private static void EnsureEmpty(int productsCount)
        {
            if (productsCount > 0)
            {
                throw new BusinessRuleException(
                    $"У категорії є товари ({productsCount}). Видалити можна лише порожню категорію — цю позначте на видалення.");
            }
        }

        private void EnsureProductManager()
        {
            if (!_currentUser.IsProductManager)
            {
                throw new BusinessRuleException("Доступ дозволено лише менеджеру товарів.");
            }
        }

        private static CategoryDTO Normalize(CategoryDTO category)
        {
            var description = category.Description?.Trim();
            return new CategoryDTO
            {
                CategoryId = category.CategoryId,
                CategoryName = (category.CategoryName ?? string.Empty).Trim(),
                Description = string.IsNullOrEmpty(description) ? null : description,
                IsDeleted = category.IsDeleted,
                RowInsertTime = category.RowInsertTime
            };
        }

        private void Validate(CategoryDTO category)
        {
            var errors = ValidateFields(category);

            if (errors.Count == 0 && IsDuplicate(category, _categoryDal.GetAll()))
                errors.Add(DuplicateMessage(category));

            if (errors.Count > 0)
                throw new BusinessRuleException(errors);
        }

        private async Task ValidateAsync(CategoryDTO category, CancellationToken cancellationToken)
        {
            var errors = ValidateFields(category);

            if (errors.Count == 0 && await IsDuplicateAsync(category, cancellationToken).ConfigureAwait(false))
                errors.Add(DuplicateMessage(category));

            if (errors.Count > 0)
                throw new BusinessRuleException(errors);
        }

        private static string DuplicateMessage(CategoryDTO category) => $"Категорія \"{category.CategoryName}\" вже існує.";

        private static List<string> ValidateFields(CategoryDTO category)
        {
            var errors = new List<string>();

            if (category.CategoryName.Length == 0)
                errors.Add("Назва категорії обов'язкова.");
            else if (category.CategoryName.Length > NameMaxLength)
                errors.Add($"Назва категорії не може бути довшою за {NameMaxLength} символів.");

            if (category.Description?.Length > DescriptionMaxLength)
                errors.Add($"Опис не може бути довшим за {DescriptionMaxLength} символів.");

            return errors;
        }

        private static bool IsDuplicate(CategoryDTO category, IEnumerable<CategoryDTO> categories)
        {
            return categories.Any(c =>
                c.CategoryId != category.CategoryId &&
                string.Equals(c.CategoryName, category.CategoryName, StringComparison.CurrentCultureIgnoreCase));
        }
    }
}