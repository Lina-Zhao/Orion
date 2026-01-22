using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using server.Services;

namespace server.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = "Bearer")]
public class MeController : ControllerBase
{
    private readonly IUserContextService _userContext;

    public MeController(IUserContextService userContext)
    {
        _userContext = userContext;
    }

    [HttpGet]
    public IActionResult GetMe()
    {
        if (_userContext.CurrentUser == null)
            return Unauthorized();

        return Ok(new
        {
            _userContext.CurrentUser.Id,
            _userContext.CurrentUser.Oid,
            _userContext.CurrentUser.Email,
            _userContext.CurrentUser.Name,
            Role = _userContext.CurrentUser.Role.ToString()
        });
    }
}
