using ContentFlow.Application.DTOs.UserProfileSubscriptionDTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Subscriptions.Queries;

public record GetUserFollowingQuery(int RequesterUserId, int UserProfileId)
    : IRequest<List<SubscriptionWithFollowingProfileDto>>;
