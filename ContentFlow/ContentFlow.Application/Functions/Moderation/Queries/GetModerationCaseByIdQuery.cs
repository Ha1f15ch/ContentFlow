using ContentFlow.Application.DTOs.ModerationDTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Moderation.Queries;

public record GetModerationCaseByIdQuery(int CaseId, int RequesterId) : IRequest<ModerationCaseDetailsDto>;
