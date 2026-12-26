using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Tags.Queries;

public record GetTagsByIdQuery(int TagId) : IRequest<TagDto>;