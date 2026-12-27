using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Posts.Queries;

public record GetFreshPostsQuery(
    int AfterPostId,
    int? CurrentUserId,
    IReadOnlyList<int> ExcludePostIds) : IRequest<FreshPostsResultDto>;
