using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StoreDTO;

namespace StoreDAL.EF.Interfaces
{
    public interface IUserDAL
    {
        UserDTO Create(UserDTO user);
        List<UserDTO> GetAll();
        UserDTO? GetById(int id);

        UserDTO? GetByLogin(string login);

        bool Update(UserDTO user);
        bool Delete(int id);

        // Id ролі за назвою (null — такої ролі немає)
        int? GetRoleIdByName(string roleName);

        Task<UserDTO?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<UserDTO?> GetByLoginAsync(string login, CancellationToken cancellationToken = default);
        Task<UserDTO> CreateAsync(UserDTO user, CancellationToken cancellationToken = default);
        Task<bool> UpdateAsync(UserDTO user, CancellationToken cancellationToken = default);
        Task<int?> GetRoleIdByNameAsync(string roleName, CancellationToken cancellationToken = default);
    }
}