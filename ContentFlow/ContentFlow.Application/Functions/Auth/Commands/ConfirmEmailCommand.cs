using ContentFlow.Application.Common;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Auth.Commands;

public record ConfirmEmailCommand(
    string Email,
    string Code) : IRequest<AuthResult>;