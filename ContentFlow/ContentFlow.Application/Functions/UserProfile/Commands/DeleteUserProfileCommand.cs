using ContentFlow.Application.Common;
using LazyAlexator;

namespace ContentFlow.Application.Functions.UserProfile.Commands;

public record DeleteUserProfileCommand(int UserId) : IRequest<CommonResult>;