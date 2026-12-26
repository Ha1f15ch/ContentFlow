using ContentFlow.Application.DTOs.UserProfileDTOs;
using ContentFlow.Application.Functions.UserProfile.Commands;
using ContentFlow.Application.Interfaces.Common;
using ContentFlow.Application.Interfaces.FileStorage;
using ContentFlow.Application.Interfaces.UserProfile;
using ContentFlow.Application.Interfaces.Users;
using ContentFlow.Domain.Exceptions;
using LazyAlexator;
using Microsoft.Extensions.Logging;

namespace ContentFlow.Application.Functions.UserProfile.Handlers;

public class UpdateUserAvatarCommandHandler : IRequestHandler<UpdateUserAvatarCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _userProfileRepository;
    private readonly ILogger<UpdateUserAvatarCommandHandler> _logger;
    private readonly IFileStorageService _fileStorageService;
    private readonly IUserService _userService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateUserAvatarCommandHandler(
        IUserProfileRepository userProfileRepository,
        ILogger<UpdateUserAvatarCommandHandler> logger,
        IFileStorageService fileStorageService,
        IUserService userService,
        IUnitOfWork unitOfWork)
    {
        _userProfileRepository = userProfileRepository;
        _logger = logger;
        _fileStorageService = fileStorageService;
        _userService = userService;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserProfileDto> Handle(UpdateUserAvatarCommand command, CancellationToken cancellationToken)
    {
        _logger.LogInformation("UpdateUserAvatar processing ...");
        
        var profile  = await _userProfileRepository.GetByUserIdAsync(command.UserId, cancellationToken);

        if (profile == null)
        {
            _logger.LogError($"No profile found for user id {command.UserId}");
            throw new NotFoundException("Profile not found");
        }

        if (!string.IsNullOrEmpty(profile.AvatarUrl))
        {
            _logger.LogWarning("Avatar url already exists. Remove old avatar.");
            await _fileStorageService.DeleteAvatarAsync(profile.AvatarUrl, cancellationToken);
        }
        
        _logger.LogInformation("Upload new avatar ...");
        var newAvatarUri = await _fileStorageService.UploadAvatarAsync(command.UserId, command.AvatarFile, cancellationToken);
        
        _logger.LogInformation("Upload new avatar complete.");
        
        profile.UpdateUserAvatarUri(newAvatarUri);
        var result = await _userProfileRepository.UpdateAsync(profile, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var user = await _userService.GetByIdAsync(profile.UserId, cancellationToken);
        
        return new UserProfileDto(
            result.Id, 
            result.UserId, 
            user.UserName,
            result.FirstName, 
            result.LastName, 
            result.MiddleName, 
            result.BirthDate, 
            result.CalculateAgeByBirthDate(), 
            result.City, 
            result.Bio, 
            result.AvatarUrl, 
            result.Gender.ToString(), 
            result.CreatedAt, 
            result.UpdatedAt, 
            result.IsDeleted,
            null);
    }
}