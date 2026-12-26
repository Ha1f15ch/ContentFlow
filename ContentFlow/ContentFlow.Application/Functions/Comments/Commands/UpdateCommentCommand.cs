using ContentFlow.Application.DTOs;
using LazyAlexator;

namespace ContentFlow.Application.Functions.Comments.Commands;

public record UpdateCommentCommand(
    int CommentId, 
    int PostId,
    string NewCommentText, 
    int AuthorId) : IRequest<Unit>;
