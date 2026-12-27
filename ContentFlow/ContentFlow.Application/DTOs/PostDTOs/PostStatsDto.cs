using ContentFlow.Domain.Enums;

namespace ContentFlow.Application.DTOs;

public record PostStatsDto(
    int Id,
    int CommentCount,
    int LikesCount,
    int DislikesCount,
    ReactionType? CurrentUserReaction);
