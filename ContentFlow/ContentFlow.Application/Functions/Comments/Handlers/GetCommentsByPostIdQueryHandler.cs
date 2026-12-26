using ContentFlow.Application.DTOs;
using ContentFlow.Application.Functions.Comments.Queries;
using ContentFlow.Application.Interfaces.Comment;
using ContentFlow.Application.Interfaces.CommentReaction;
using ContentFlow.Application.Interfaces.Posts;
using ContentFlow.Application.Interfaces.UserProfile;
using ContentFlow.Application.Interfaces.Users;
using ContentFlow.Domain.Exceptions;
using LazyAlexator;
using Microsoft.Extensions.Logging;

namespace ContentFlow.Application.Functions.Comments.Handlers;

public class GetCommentsByPostIdQueryHandler : IRequestHandler<GetCommentsByPostIdQuery, List<CommentDto>>
{
    private readonly ICommentRepository _commentRepository;
    private readonly IPostRepository _postRepository;
    private readonly IUserService  _userService;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly IPostCommentsService _postCommentsService;
    private readonly ICommentReactionRepository _commentReactionRepository;
    private readonly ILogger<GetCommentsByPostIdQueryHandler> _logger;
    
    public GetCommentsByPostIdQueryHandler(
        ICommentRepository commentRepository,
        IPostRepository postRepository,
        IUserService userService,
        IUserProfileRepository userProfileRepository,
        IPostCommentsService postCommentsService,
        ICommentReactionRepository commentReactionRepository,
        ILogger<GetCommentsByPostIdQueryHandler> logger)
    {
        _commentRepository = commentRepository;
        _postRepository = postRepository;
        _userService = userService;
        _userProfileRepository = userProfileRepository;
        _postCommentsService = postCommentsService;
        _commentReactionRepository = commentReactionRepository;
        _logger = logger;
    }

    public async Task<List<CommentDto>> Handle(GetCommentsByPostIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching comments for post ID: {PostId}", request.PostId);

        var post = await _postRepository.GetByIdAsync(request.PostId, cancellationToken);

        if (post == null)
        {
            _logger.LogWarning("Failed to load comments: post not found. PostId: {PostId}", request.PostId);
            throw new NotFoundException($"Post with id: {request.PostId} not found");
        }
        
        var includeDeleted = request.UserId > 0;

        _logger.LogDebug("Loading approved comments for post {PostId}", request.PostId);
        var postComments = await _commentRepository.GetVisibleByPostIdAsync(
            request.PostId,
            includeDeleted,
            cancellationToken);

        if (!postComments.Any())
            return new List<CommentDto>();

        _logger.LogInformation("Loaded {CommentCount} approved comments for post {PostId}", postComments.Count, request.PostId);

        var authorIds = postComments.Select(c => c.AuthorId).Distinct().ToList();
        _logger.LogDebug("Fetching user data for {UserCount} authors", authorIds.Count);

        var users = await _userService.GetByIdsAsync(authorIds, cancellationToken);
        var userDict = users.ToDictionary(u => u.Id, u => $"{u.UserName}".Trim());
        var authorProfileIds = new Dictionary<int, int>();

        foreach (var authorId in authorIds)
        {
            var profile = await _userProfileRepository.GetByUserIdAsync(authorId, cancellationToken);
            if (profile != null)
            {
                authorProfileIds[authorId] = profile.Id;
            }
        }

        var likesCounts = new Dictionary<int, int>();
        var dislikesCounts = new Dictionary<int, int>();
        var currentUserReactions = new Dictionary<int, Domain.Enums.ReactionType?>();

        foreach (var comment in postComments)
        {
            likesCounts[comment.Id] = await _commentReactionRepository.GetCountByReactionTypeAsync(
                comment.Id,
                Domain.Enums.ReactionType.Like,
                cancellationToken);
            dislikesCounts[comment.Id] = await _commentReactionRepository.GetCountByReactionTypeAsync(
                comment.Id,
                Domain.Enums.ReactionType.Dislike,
                cancellationToken);
            currentUserReactions[comment.Id] = request.UserId <= 0
                ? null
                : (await _commentReactionRepository.GetByCommentAndUserAsync(
                    comment.Id,
                    request.UserId,
                    cancellationToken))?.ReactionType;
        }

        _logger.LogDebug("Building comment tree structure for {CommentCount} comments", postComments.Count);
        
        var commentTree = _postCommentsService.BuildCommentsTree(
            postComments,
            userDict,
            authorProfileIds,
            likesCounts,
            dislikesCounts,
            currentUserReactions);
        
        _logger.LogInformation("Successfully built comment tree with {RootCount} root comments for post {PostId}", 
            commentTree.Count, request.PostId);

        return commentTree;
    }
}
