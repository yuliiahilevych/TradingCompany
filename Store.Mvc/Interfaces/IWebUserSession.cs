using StoreBL.Users;
using StoreDTO;

namespace Store.Mvc.Interfaces;
public interface IWebUserSession : ICurrentUser
{
    Task SignInAsync(UserDTO user, bool isPersistent);
    Task SignOutAsync();
}
