using StoreDTO;

namespace StoreBL.Categories
{
    public interface ICategoryService
    {
        List<CategoryDTO> GetAll();
        CategoryDTO? GetById(int categoryId);

        CategoryDTO Create(CategoryDTO category);
        bool Update(CategoryDTO category);

        bool MarkDeleted(int categoryId); // Позначити на видалення: усі товари категорії блокуються
       
        bool Restore(int categoryId); // Зняти позначку- товари лишаються заблокованими 
        bool Delete(int categoryId);

        Task<List<CategoryDTO>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<CategoryDTO?> GetByIdAsync(int categoryId, CancellationToken cancellationToken = default);
        Task<CategoryDTO> CreateAsync(CategoryDTO category, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(CategoryDTO category, CancellationToken cancellationToken = default);
        Task<bool> MarkDeletedAsync(int categoryId, CancellationToken cancellationToken = default);
        Task<bool> RestoreAsync(int categoryId, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int categoryId, CancellationToken cancellationToken = default);
        Task<bool> IsDuplicateAsync(CategoryDTO category, CancellationToken cancellationToken = default);
    }
}