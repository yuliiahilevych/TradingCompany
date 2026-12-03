using StoreDTO;

namespace StoreBL.Users
{
    public interface IUserSession : ICurrentUser
    {
        void SignIn(UserDTO user);
        void SignOut();
    }
}