using ContentFlow.Application.DTOs;
using ContentFlow.Application.Exceptions;
using ContentFlow.Application.Functions.Users.Queries;
using ContentFlow.Application.Interfaces.Comment;
using ContentFlow.Application.Interfaces.Posts;
using ContentFlow.Application.Interfaces.Users;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Users.Handlers;

public class SearchMentionUsersQueryHandler : IRequestHandler<SearchMentionUsersQuery, List<MentionUserDto>>
{
    private readonly IPostRepository _postRepository;
    private readonly ICommentRepository _commentRepository;
    private readonly IUserService _userService;

    public SearchMentionUsersQueryHandler(
        IPostRepository postRepository,
        ICommentRepository commentRepository,
        IUserService userService)
    {
        _postRepository = postRepository;
        _commentRepository = commentRepository;
        _userService = userService;
    }

    public async Task<List<MentionUserDto>> Handle(SearchMentionUsersQuery request, CancellationToken cancellationToken)
    {
        var post = await _postRepository.GetByIdAsync(request.PostId, cancellationToken);
        if (post == null)
        {
            throw new NotFoundException("Post not found");
        }

        var comments = await _commentRepository.GetVisibleByPostIdAsync(
            request.PostId,
            includeDeleted: false,
            cancellationToken);

        var participantIds = comments
            .Select(comment => comment.AuthorId)
            .Append(post.AuthorId)
            .Where(userId => userId != request.CurrentUserId)
            .Distinct()
            .ToList();

        if (participantIds.Count == 0)
        {
            return [];
        }

        var query = (request.Query ?? string.Empty).Trim().TrimStart('@');
        var limit = Math.Clamp(request.Limit, 1, 10);
        var users = await _userService.GetByIdsAsync(participantIds, cancellationToken);

        return users
            .Where(user => string.IsNullOrWhiteSpace(query)
                           || user.UserName.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(user => user.UserName)
            .Take(limit)
            .Select(user => new MentionUserDto(user.Id, user.UserName, user.AvatarUrl))
            .ToList();
    }
}
