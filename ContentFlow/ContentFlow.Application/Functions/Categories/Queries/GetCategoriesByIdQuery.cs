using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Categories.Queries;

public record GetCategoriesByIdQuery(int CategoryId) : IRequest<CategoryDto>;