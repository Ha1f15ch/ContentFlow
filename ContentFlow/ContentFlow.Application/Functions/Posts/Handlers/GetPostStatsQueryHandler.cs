using ContentFlow.Application.DTOs;
using ContentFlow.Application.Functions.Posts.Queries;
using ContentFlow.Application.Interfaces.Posts;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Posts.Handlers;

public class GetPostStatsQueryHandler : IRequestHandler<GetPostStatsQuery, List<PostStatsDto>>
{
    private readonly IPostRepository _postRepository;

    public GetPostStatsQueryHandler(IPostRepository postRepository)
    {
        _postRepository = postRepository;
    }

    public Task<List<PostStatsDto>> Handle(GetPostStatsQuery request, CancellationToken cancellationToken)
    {
        return _postRepository.GetStatsByIdsAsync(
            request.PostIds,
            request.CurrentUserId,
            cancellationToken);
    }
}
