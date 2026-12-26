using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Users.Queries;

public record SearchMentionUsersQuery(
    int PostId,
    int CurrentUserId,
    string Query,
    int Limit) : IRequest<List<MentionUserDto>>;
