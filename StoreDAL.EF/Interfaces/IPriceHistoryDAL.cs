using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StoreDTO;

namespace StoreDAL.EF.Interfaces
{
    public interface IPriceHistoryDAL
    {
        PriceHistoryDTO Create(PriceHistoryDTO history);
        List<PriceHistoryDTO> GetAll();
        PriceHistoryDTO? GetById(int id);
        bool Update(PriceHistoryDTO history);
        bool Delete(int id);

        Task<List<PriceHistoryDTO>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<PriceHistoryDTO> CreateAsync(PriceHistoryDTO history, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}