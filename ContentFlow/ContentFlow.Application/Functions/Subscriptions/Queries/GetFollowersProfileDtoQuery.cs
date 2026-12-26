using ContentFlow.Application.DTOs.UserProfileSubscriptionDTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Subscriptions.Queries;

public record GetFollowersProfileDtoQuery(int UserId) : IRequest<List<SubscriptionWithFollowingProfileDto>>;