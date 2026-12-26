using LazyAlexator;

namespace ContentFlow.Application.Functions.Subscriptions.Commands;

public record PauseSubscriptionCommand(int FollowerUserId, int FollowingProfileId) : IRequest<Unit>;