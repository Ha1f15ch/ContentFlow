using ContentFlow.Application.Functions.Users.Queries;
using ContentFlow.Application.Security;
using ContentFlow.Application.Exceptions;
using LazyAlexator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ContentFlow.Web.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("mentions")]
    public async Task<IActionResult> SearchMentions(
        [FromQuery] int postId,
        [FromQuery] string query,
        [FromQuery] int limit = 8)
    {
        try
        {
            var currentUserId = User.GetAuthenticatedUserId();
            var result = await _mediator.Send(
                new SearchMentionUsersQuery(postId, currentUserId, query ?? string.Empty, limit));
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
