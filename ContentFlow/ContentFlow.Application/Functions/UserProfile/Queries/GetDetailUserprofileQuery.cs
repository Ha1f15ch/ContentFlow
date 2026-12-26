using ContentFlow.Application.DTOs.UserProfileDTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.UserProfile.Queries;

public record GetDetailUserprofileQuery(int RequesterId, int UserProfileId) : IRequest<UserProfileDto>;