using ContentFlow.Application.DTOs.UserProfileDTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.UserProfile.Queries;

public record GetUserProfileQuery(int RequesterUserId, int UserProfileId) : IRequest<UserProfileDto>;