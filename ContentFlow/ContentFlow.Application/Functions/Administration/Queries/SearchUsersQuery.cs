using ContentFlow.Application.Common;
using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Administration.Queries;

public record SearchUsersQuery(string Query, int Limit) : IRequest<List<UserDto>>;