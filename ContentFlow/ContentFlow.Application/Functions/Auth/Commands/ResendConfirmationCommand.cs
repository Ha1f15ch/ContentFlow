using ContentFlow.Application.Common;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Auth.Commands;

public record ResendConfirmationCommand(string Email) :  IRequest<AuthResult>;