using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Models;

namespace TableReserve.Web.Infrastructure;

public abstract class AppController : Controller
{
    /// <summary>The signed-in user as the service layer understands them.</summary>
    protected UserContext Actor => User.ToUserContext();
}
