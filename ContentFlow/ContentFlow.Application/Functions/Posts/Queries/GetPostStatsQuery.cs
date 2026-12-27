using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Posts.Queries;

public record GetPostStatsQuery(
    IReadOnlyList<int> PostIds,
    int? CurrentUserId) : IRequest<List<PostStatsDto>>;
