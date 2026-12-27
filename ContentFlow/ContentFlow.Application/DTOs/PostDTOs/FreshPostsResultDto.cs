namespace ContentFlow.Application.DTOs;

public record FreshPostsResultDto(
    List<PostDto> Items,
    int FollowedCount,
    int OtherCount,
    int RemainingCount);
