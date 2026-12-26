using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Posts.Queries;

public record GetPostByIdQuery(int Id, int? CurrentUserId = null):  IRequest<PostDto>;