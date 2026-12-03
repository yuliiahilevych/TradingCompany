using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StoreDTO;

namespace StoreDAL.EF.Interfaces
{
    public interface IProductDAL
    {
        ProductDTO Create(ProductDTO product);
        List<ProductDTO> GetAll();
        ProductDTO? GetById(int id);
        bool Update(ProductDTO product);
        bool Delete(int id);

        Task<List<ProductDTO>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<ProductDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<ProductDTO> CreateAsync(ProductDTO product, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(ProductDTO product, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}