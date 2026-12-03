using StoreDTO;

namespace StoreBL.Users
{
    public interface ICurrentUser
    {
        UserDTO? CurrentUser { get; }
        bool IsAuthenticated { get; }
        bool IsProductManager { get; }
    }
}
