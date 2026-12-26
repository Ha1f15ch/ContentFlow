namespace ContentFlow.Application.DTOs;

public record MentionUserDto(
    int Id,
    string UserName,
    string? AvatarUrl);
