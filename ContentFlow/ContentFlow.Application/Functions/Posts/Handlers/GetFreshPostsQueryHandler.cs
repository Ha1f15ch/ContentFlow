using ContentFlow.Application.DTOs;
using ContentFlow.Application.Functions.Posts.Queries;
using ContentFlow.Application.Interfaces.Posts;
using ContentFlow.Application.Interfaces.Subscription;
using ContentFlow.Application.Interfaces.UserProfile;
using ContentFlow.Application.Interfaces.Users;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Posts.Handlers;

public class GetFreshPostsQueryHandler : IRequestHandler<GetFreshPostsQuery, FreshPostsResultDto>
{
    private const int FollowedLimit = 10;
    private const int OtherLimit = 5;

    private readonly IPostRepository _postRepository;
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IUserService _userService;

    public GetFreshPostsQueryHandler(
        IPostRepository postRepository,
        IUserProfileRepository userProfileRepository,
        ISubscriptionRepository subscriptionRepository,
        IUserService userService)
    {
        _postRepository = postRepository;
        _userProfileRepository = userProfileRepository;
        _subscriptionRepository = subscriptionRepository;
        _userService = userService;
    }

    public async Task<FreshPostsResultDto> Handle(GetFreshPostsQuery request, CancellationToken cancellationToken)
    {
        var cursor = await _postRepository.GetByIdAsync(request.AfterPostId, cancellationToken);
        if (cursor == null)
        {
            return new FreshPostsResultDto([], 0, 0, 0);
        }

        var followingAuthorIds = new List<int>();
        var priorityAuthorIds = new HashSet<int>();

        if (request.CurrentUserId.HasValue)
        {
            priorityAuthorIds.Add(request.CurrentUserId.Value);

            var profile = await _userProfileRepository.GetByUserIdAsync(
                request.CurrentUserId.Value,
                cancellationToken);

            if (profile != null)
            {
                followingAuthorIds = await _subscriptionRepository.GetFollowingAuthorUserIdsAsync(
                    profile.Id,
                    cancellationToken);

                foreach (var authorId in followingAuthorIds)
                {
                    priorityAuthorIds.Add(authorId);
                }
            }
        }

        var newerPosts = await _postRepository.GetPublishedNewerThanAsync(
            cursor.CreatedAt,
            cursor.Id,
            request.ExcludePostIds,
            request.CurrentUserId,
            cancellationToken);

        var followedPosts = newerPosts
            .Where(post => priorityAuthorIds.Contains(post.AuthorId))
            .Take(FollowedLimit)
            .ToList();

        var otherPosts = newerPosts
            .Where(post => !priorityAuthorIds.Contains(post.AuthorId))
            .Take(OtherLimit)
            .ToList();

        var selectedPosts = followedPosts
            .Concat(otherPosts)
            .OrderByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.Id)
            .ToList();

        var items = await MapToDtosAsync(selectedPosts, cancellationToken);
        var followingSet = followingAuthorIds.ToHashSet();
        var followedCount = items.Count(post => followingSet.Contains(post.AuthorId));

        return new FreshPostsResultDto(
            items,
            followedCount,
            items.Count - followedCount,
            Math.Max(0, newerPosts.Count - selectedPosts.Count));
    }

    private async Task<List<PostDto>> MapToDtosAsync(
        List<PostReadModel> posts,
        CancellationToken cancellationToken)
    {
        if (posts.Count == 0)
        {
            return [];
        }

        var authorIds = posts.Select(post => post.AuthorId).Distinct().ToList();
        var authors = await _userService.GetByIdsAsync(authorIds, cancellationToken);
        var authorDict = authors.ToDictionary(author => author.Id, author => author);
        var authorProfileIds = new Dictionary<int, int>();

        foreach (var authorId in authorIds)
        {
            var profile = await _userProfileRepository.GetByUserIdAsync(authorId, cancellationToken);
            if (profile != null)
            {
                authorProfileIds[authorId] = profile.Id;
            }
        }

        return posts.Select(post =>
        {
            var author = authorDict.GetValueOrDefault(post.AuthorId);
            authorProfileIds.TryGetValue(post.AuthorId, out var authorProfileId);

            return new PostDto(
                post.Id,
                post.Title,
                post.Slug,
                post.Excerpt,
                post.Content,
                post.AuthorId,
                authorProfileId == 0 ? null : authorProfileId,
                author != null ? $"{author.UserName}".Trim() : "Unknown Author",
                author?.AvatarUrl,
                post.Status,
                post.CreatedAt,
                post.PublishedAt,
                [],
                post.CommentCount,
                post.LikesCount,
                post.DislikesCount,
                post.CurrentUserReaction);
        }).ToList();
    }
}
