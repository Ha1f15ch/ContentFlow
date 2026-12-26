using AutoMapper;
using ContentFlow.Application.DTOs;
using ContentFlow.Application.Exceptions;
using ContentFlow.Application.Functions.Posts.Queries;
using ContentFlow.Application.Interfaces.Comment;
using ContentFlow.Application.Interfaces.PostReaction;
using ContentFlow.Application.Interfaces.Posts;
using ContentFlow.Application.Interfaces.UserProfile;
using ContentFlow.Application.Interfaces.Users;
using LazyAlexator;
using Microsoft.Extensions.Logging;

namespace ContentFlow.Application.Functions.Posts.Handlers;

public class GetPostByIdQueryHandler : IRequestHandler<GetPostByIdQuery, PostDto>
{
    private readonly IPostRepository _postRepository;
    private readonly IMapper _mapper;
    private readonly IMediator _mediator;
    private readonly IUserService  _userService;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly ICommentRepository _commentRepository;
    private readonly IPostReactionRepository _postReactionRepository;
    private readonly ILogger<GetPostByIdQueryHandler> _logger;
    
    public GetPostByIdQueryHandler(
        IPostRepository postRepository, 
        IMapper mapper, 
        IMediator mediator, 
        IUserService userService, 
        IUserProfileRepository userProfileRepository,
        ICommentRepository commentRepository,
        IPostReactionRepository postReactionRepository,
        ILogger<GetPostByIdQueryHandler> logger)
    {
        _postRepository = postRepository;
        _mapper = mapper;
        _mediator = mediator;
        _userService = userService;
        _userProfileRepository = userProfileRepository;
        _commentRepository = commentRepository;
        _postReactionRepository = postReactionRepository;
        _logger = logger;
    }

    public async Task<PostDto> Handle(GetPostByIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Fetching post by ID: {PostId}", request.Id);

        var post = await _postRepository.GetByIdAsync(request.Id, cancellationToken);
        
        if (post == null)
        {
            _logger.LogWarning("Post not found for ID: {PostId}", request.Id);
            throw new NotFoundException($"Post with ID {request.Id} was not found.");
        }

        _logger.LogInformation("Post found: '{Title}' by user {AuthorId}, Status: {Status}", 
            post.Title, post.AuthorId, post.Status);

        var author = await _userService.GetByIdAsync(post.AuthorId, cancellationToken);
        if (author == null)
        {
            _logger.LogError("Author not found for post {PostId}, AuthorId: {AuthorId}", post.Id, post.AuthorId);
            throw new InvalidOperationException($"Author with ID {post.AuthorId} not found.");
        }

        var commentCount = await _commentRepository.GetCountAsync(post.Id, cancellationToken);
        _logger.LogDebug("Post {PostId} has {CommentCount} approved comments", post.Id, commentCount);
        
        var likesCount = await _postReactionRepository.GetCountByReactionTypeAsync(
            post.Id,
            Domain.Enums.ReactionType.Like,
            cancellationToken);
        
        var dislikesCount = await _postReactionRepository.GetCountByReactionTypeAsync(
            post.Id,
            Domain.Enums.ReactionType.Dislike,
            cancellationToken);
        
        var currentUserReaction = request.CurrentUserId is null
            ? null
            : (await _postReactionRepository.GetByPostAndUserAsync(
                post.Id,
                request.CurrentUserId.Value,
                cancellationToken))?.ReactionType;
        
        var authorProfile = await _userProfileRepository.GetByUserIdAsync(post.AuthorId, cancellationToken);

        var tagDtos = post.PostTags?.Select(pt => new TagDto(
            pt.Tag.Id,
            pt.Tag.Name,
            pt.Tag.Slug)).ToList() ?? new List<TagDto>();

        _logger.LogInformation("Successfully built PostDto for post: {PostId}", post.Id);

        return new PostDto(
            post.Id,
            post.Title,
            post.Slug,
            post.Excerpt,
            post.Content,
            post.AuthorId,
            authorProfile?.Id,
            $"{author.UserName}".Trim(),
            author.AvatarUrl,
            post.Status,
            post.CreatedAt,
            post.PublishedAt,
            tagDtos,
            commentCount,
            likesCount,
            dislikesCount,
            currentUserReaction);
    }
}