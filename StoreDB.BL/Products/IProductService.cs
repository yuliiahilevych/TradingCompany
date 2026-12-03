using StoreDTO;

namespace StoreBL.Products
{
    public interface IProductService
    {
        List<ProductDTO> GetAll();
        ProductDTO? GetById(int productId);

        List<ProductDTO> Search(string? text, int? categoryId);

        ProductDTO Create(ProductDTO product);

        bool Update(ProductDTO product);

        bool Block(int productId);
        bool Unblock(int productId);

        bool Delete(int productId);

        List<PriceHistoryDTO> GetPriceHistory(int productId);

        Task<ProductDTO?> GetByIdAsync(int productId, CancellationToken cancellationToken = default);
        Task<List<ProductDTO>> SearchAsync(string? text, int? categoryId, CancellationToken cancellationToken = default);
        Task<ProductDTO> CreateAsync(ProductDTO product, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(ProductDTO product, CancellationToken cancellationToken = default);
        Task<bool> BlockAsync(int productId, CancellationToken cancellationToken = default);
        Task<bool> UnblockAsync(int productId, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken = default);
        Task<List<PriceHistoryDTO>> GetPriceHistoryAsync(int productId, CancellationToken cancellationToken = default);
        Task<bool> IsDuplicateAsync(ProductDTO product, CancellationToken cancellationToken = default);

    }
}