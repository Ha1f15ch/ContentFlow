using System.Globalization;
using ContentFlow.Application.Common;
using ContentFlow.Application.DTOs;
using ContentFlow.Application.Interfaces.Posts;
using ContentFlow.Application.Specifications;
using ContentFlow.Application.Specifications.Posts;
using ContentFlow.Domain.Entities;
using ContentFlow.Domain.Enums;
using ContentFlow.Infrastructure.DatabaseEngine;
using Microsoft.EntityFrameworkCore;

namespace ContentFlow.Infrastructure.Repositories;

public class PostRepository : IPostRepository
{
    private readonly ApplicationDbContext _context;

    public PostRepository(ApplicationDbContext context)
    {
        _context = context;
    }
    
    public async Task<Post?> GetByIdAsync(int id, CancellationToken ct)
    {
        var post = await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post == null)
        {
            Console.WriteLine($"Post with ID {id} not found.");
        }
        
        return post;
    }

    public async Task<PaginatedResult<PostReadModel>> GetAllAsync(
        int page,
        int pageSize,
        PostFilter? filter,
        int? currentUserId = null,
        CancellationToken ct = default)
    {
        var baseQuery = _context.Posts
            .AsNoTracking()
            .Apply(
                new PostVisibilitySpecification(currentUserId),
                new PostFilterSpecification(filter),
                new PostSortingSpecification(filter?.Sort)
            );

        var totalCount = await baseQuery.CountAsync(ct);
        
        var posts = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var postReadModels = await MapToReadModelsAsync(posts, currentUserId, ct);

        return new PaginatedResult<PostReadModel>(
            postReadModels,
            totalCount,
            page,
            pageSize);
    }

    public async Task<List<Post>> GetPublishedAsync(CancellationToken ct)
    {
        return await _context.Posts
            .AsNoTracking()
            .Where(p => p.Status == PostStatus.Published)
            .ToListAsync(ct);
    }

    public async Task<List<Post>> GetByAuthorIdAsync(int authorId, CancellationToken ct)
    {
        return await _context.Posts
            .AsNoTracking()
            .Where(p => p.AuthorId == authorId)
            .ToListAsync(ct);
    }

    public async Task AddAsync(Post post, CancellationToken ct)
    {
        await _context.Posts.AddAsync(post, ct);
    }

    public Task UpdateAsync(Post post, CancellationToken ct)
    {
        _context.Posts.Update(post);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Post post, CancellationToken ct)
    {
        post.MarkAsDeleted();
        _context.Posts.Update(post);
        return Task.CompletedTask;
    }

    public async Task<List<PostReadModel>> GetPublishedNewerThanAsync(
        DateTime createdAt,
        int postId,
        IReadOnlyCollection<int> excludePostIds,
        int? currentUserId = null,
        CancellationToken ct = default)
    {
        var excludeIds = excludePostIds.Count == 0
            ? new List<int>()
            : excludePostIds.Distinct().ToList();

        var query = _context.Posts
            .AsNoTracking()
            .Where(post => post.Status == PostStatus.Published)
            .Where(post =>
                post.CreatedAt > createdAt ||
                (post.CreatedAt == createdAt && post.Id > postId));

        if (excludeIds.Count > 0)
        {
            query = query.Where(post => !excludeIds.Contains(post.Id));
        }

        var posts = await query
            .OrderByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.Id)
            .ToListAsync(ct);

        return await MapToReadModelsAsync(posts, currentUserId, ct);
    }

    public async Task<List<PostStatsDto>> GetStatsByIdsAsync(
        IReadOnlyCollection<int> postIds,
        int? currentUserId = null,
        CancellationToken ct = default)
    {
        var ids = postIds.Distinct().Take(20).ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var existingIds = await _context.Posts
            .AsNoTracking()
            .Where(post => ids.Contains(post.Id) && post.Status == PostStatus.Published)
            .Select(post => post.Id)
            .ToListAsync(ct);

        if (existingIds.Count == 0)
        {
            return [];
        }

        var commentCounts = await _context.Comments
            .AsNoTracking()
            .Where(comment => existingIds.Contains(comment.PostId))
            .GroupBy(comment => comment.PostId)
            .Select(group => new { PostId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.PostId, item => item.Count, ct);

        var reactionCounts = await _context.PostReactions
            .AsNoTracking()
            .Where(reaction => existingIds.Contains(reaction.PostId))
            .GroupBy(reaction => new { reaction.PostId, reaction.ReactionType })
            .Select(group => new { group.Key.PostId, group.Key.ReactionType, Count = group.Count() })
            .ToListAsync(ct);

        var currentUserReactions = currentUserId.HasValue
            ? await _context.PostReactions
                .AsNoTracking()
                .Where(reaction => existingIds.Contains(reaction.PostId) && reaction.UserId == currentUserId.Value)
                .ToDictionaryAsync(reaction => reaction.PostId, reaction => (ReactionType?)reaction.ReactionType, ct)
            : new Dictionary<int, ReactionType?>();

        return existingIds.Select(postId =>
        {
            var likesCount = reactionCounts
                .Where(reaction => reaction.PostId == postId && reaction.ReactionType == ReactionType.Like)
                .Sum(reaction => reaction.Count);
            var dislikesCount = reactionCounts
                .Where(reaction => reaction.PostId == postId && reaction.ReactionType == ReactionType.Dislike)
                .Sum(reaction => reaction.Count);

            return new PostStatsDto(
                postId,
                commentCounts.GetValueOrDefault(postId, 0),
                likesCount,
                dislikesCount,
                currentUserReactions.GetValueOrDefault(postId));
        }).ToList();
    }

    private async Task<List<PostReadModel>> MapToReadModelsAsync(
        List<Post> posts,
        int? currentUserId,
        CancellationToken ct)
    {
        var postIds = posts.Select(post => post.Id).ToList();
        var authorIds = posts.Select(post => post.AuthorId).Distinct().ToList();

        var authors = await _context.Users
            .AsNoTracking()
            .Where(user => authorIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, ct);

        var commentCounts = await _context.Comments
            .AsNoTracking()
            .Where(comment => postIds.Contains(comment.PostId))
            .GroupBy(comment => comment.PostId)
            .Select(group => new { PostId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.PostId, item => item.Count, ct);

        var reactionCounts = await _context.PostReactions
            .AsNoTracking()
            .Where(reaction => postIds.Contains(reaction.PostId))
            .GroupBy(reaction => new { reaction.PostId, reaction.ReactionType })
            .Select(group => new { group.Key.PostId, group.Key.ReactionType, Count = group.Count() })
            .ToListAsync(ct);

        var currentUserReactions = currentUserId.HasValue
            ? await _context.PostReactions
                .AsNoTracking()
                .Where(reaction => postIds.Contains(reaction.PostId) && reaction.UserId == currentUserId.Value)
                .ToDictionaryAsync(reaction => reaction.PostId, reaction => (ReactionType?)reaction.ReactionType, ct)
            : new Dictionary<int, ReactionType?>();

        return posts.Select(post =>
        {
            authors.TryGetValue(post.AuthorId, out var author);
            var likesCount = reactionCounts
                .Where(reaction => reaction.PostId == post.Id && reaction.ReactionType == ReactionType.Like)
                .Sum(reaction => reaction.Count);
            var dislikesCount = reactionCounts
                .Where(reaction => reaction.PostId == post.Id && reaction.ReactionType == ReactionType.Dislike)
                .Sum(reaction => reaction.Count);

            return new PostReadModel(
                post.Id,
                post.Title,
                post.Slug,
                post.Excerpt,
                post.Content,
                post.AuthorId,
                post.Status,
                post.CreatedAt,
                post.PublishedAt,
                commentCounts.GetValueOrDefault(post.Id, 0),
                author == null ? "Unknown Author" : (author.UserName ?? "Unknown Author"),
                author?.AuthorAvatar,
                likesCount,
                dislikesCount,
                currentUserReactions.GetValueOrDefault(post.Id));
        }).ToList();
    }
}