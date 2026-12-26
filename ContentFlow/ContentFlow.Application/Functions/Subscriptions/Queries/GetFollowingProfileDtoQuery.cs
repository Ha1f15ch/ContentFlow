using ContentFlow.Application.DTOs.UserProfileSubscriptionDTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Subscriptions.Queries;

public record GetFollowingProfileDtoQuery(int UserId) : IRequest<List<SubscriptionWithFollowerProfileDto>>;