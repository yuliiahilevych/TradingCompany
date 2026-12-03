using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StoreDTO;

namespace StoreDAL.EF.Interfaces
{
    public interface ICategoryDAL
    {
        CategoryDTO Create(CategoryDTO category);
        List<CategoryDTO> GetAll();
        CategoryDTO? GetById(int id);
        bool Update(CategoryDTO category);
        bool Delete(int id);

        Task<List<CategoryDTO>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<CategoryDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<CategoryDTO> CreateAsync(CategoryDTO category, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(CategoryDTO category, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}