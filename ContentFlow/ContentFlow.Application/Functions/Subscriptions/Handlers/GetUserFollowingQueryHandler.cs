using ContentFlow.Application.Common;
using ContentFlow.Application.DTOs.UserProfileSubscriptionDTOs;
using ContentFlow.Application.Functions.Subscriptions.Queries;
using ContentFlow.Application.Interfaces.Subscription;
using ContentFlow.Application.Interfaces.UserProfile;
using ContentFlow.Application.Interfaces.Users;
using ContentFlow.Domain.Exceptions;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Subscriptions.Handlers;

public class GetUserFollowingQueryHandler
    : IRequestHandler<GetUserFollowingQuery, List<SubscriptionWithFollowingProfileDto>>
{
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IUserService _userService;

    public GetUserFollowingQueryHandler(
        IUserProfileRepository userProfileRepository,
        ISubscriptionRepository subscriptionRepository,
        IUserService userService)
    {
        _userProfileRepository = userProfileRepository;
        _subscriptionRepository = subscriptionRepository;
        _userService = userService;
    }

    public async Task<List<SubscriptionWithFollowingProfileDto>> Handle(
        GetUserFollowingQuery request,
        CancellationToken cancellationToken)
    {
        var requesterProfile = await _userProfileRepository.GetByUserIdAsync(
            request.RequesterUserId,
            cancellationToken);

        if (requesterProfile == null)
        {
            throw new NotFoundException($"Requester UserProfile not found for user ID: {request.RequesterUserId}");
        }

        if (request.UserProfileId != requesterProfile.Id)
        {
            var canViewProfiles =
                await _userService.IsInRoleAsync(requesterProfile.UserId, RoleConstants.User) ||
                await _userService.IsInRoleAsync(requesterProfile.UserId, RoleConstants.ContentEditor) ||
                await _userService.IsInRoleAsync(requesterProfile.UserId, RoleConstants.Moderator) ||
                await _userService.IsInRoleAsync(requesterProfile.UserId, RoleConstants.Admin);

            if (!canViewProfiles)
            {
                throw new UnauthorizedAccessException("You do not have permission for watch.");
            }
        }

        var profile = await _userProfileRepository.GetByIdAsync(request.UserProfileId, cancellationToken);
        if (profile == null)
        {
            throw new NotFoundException($"Target UserProfile with ID: {request.UserProfileId}");
        }

        return await _subscriptionRepository.GetListSubscriptionFollowersByFollowerAsync(
            profile.Id,
            cancellationToken);
    }
}
