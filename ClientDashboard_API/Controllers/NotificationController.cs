using ClientDashboard_API.Authorization;
using ClientDashboard_API.Data;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Helpers.Messages;
using ClientDashboard_API.Interfaces.Helpers;
using ClientDashboard_API.Interfaces.Repositories;
using ClientDashboard_API.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Twilio.Rest.Api.V2010.Account.Sip.Domain.AuthTypes.AuthTypeCalls;

namespace ClientDashboard_API.Controllers
{
    public class NotificationController(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        IAuthorizationService authorizationService,
        ICurrentUserAccessor currentUserAccessor
        ) : BaseAPIController
    {
        [Authorize(Roles = "Trainer")]
        [HttpPost("SendTrainerBlockCompletionReminder")]
        public async Task<ActionResult<ApiResponseDto<string>>> TrainerBlockCompletionReminderAsync(int clientId)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = NotificationMessages.NotAuthorisedToRemind, Success = false });
            }

            var messageResponse = await notificationService.SendTrainerBlockReminderAsync(currentUserAccessor.GetUserId(), clientId);

            if (messageResponse.Success == false)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = messageResponse.Message, Success = false });
            }

            return Ok(new ApiResponseDto<string> { Data = messageResponse.Data, Message = messageResponse.Message, Success = true });

        }

        [Authorize(Roles = "Trainer")]
        [HttpPost("SendClientBlockCompletionReminder")]
        public async Task<ActionResult<ApiResponseDto<string>>> ClientBlockCompletionReminderAsync(int clientId)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = NotificationMessages.NotAuthorisedToRemind, Success = false });
            }

            var messageResponse = await notificationService.SendClientBlockReminderAsync(currentUserAccessor.GetUserId(), clientId);

            if (messageResponse.Success == false)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = messageResponse.Message, Success = false });
            }

            return Ok(new ApiResponseDto<string> { Data = messageResponse.Data, Message = messageResponse.Message, Success = true });

        }

        [Authorize(Roles = "Trainer,Client")]
        [HttpGet("getNotificationStatus")]
        public async Task<ActionResult<ApiResponseDto<bool>>> GetUserNotificationStatusAsync()
        {
            var user = await unitOfWork.UserRepository.GetUserByIdAsync(currentUserAccessor.GetUserId());

            if (user is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }
            return Ok(new ApiResponseDto<bool> { Data = user.NotificationsEnabled, Message = NotificationMessages.NotificationSettingLoaded, Success = true });
        }

        [Authorize(Roles = "Trainer, Client")]
        [HttpPut("changeNotificationStatus")]
        public async Task<ActionResult<ApiResponseDto<string>>> ChangeUserNotificationStatusAsync([FromBody] NotificationSmsStatusDto userInfo)
        {
            var user = await unitOfWork.UserRepository.GetUserByIdAsync(currentUserAccessor.GetUserId());

            if (user is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }

            unitOfWork.UserRepository.ChangeUserNotificationStatus(user, userInfo.NotificationStatus);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = NotificationMessages.NotificationSettingUpdateFailed, Success = false });
            }
            var statusMessage = user.NotificationsEnabled ? NotificationMessages.NotificationsEnabled : NotificationMessages.NotificationsDisabled;

            return Ok(new ApiResponseDto<string> { Data = null, Message = statusMessage, Success = true });
        }

        [Authorize(Roles = "Trainer,Client")]
        [HttpPut("markNotificationsAsRead")]
        public async Task<ActionResult<ApiResponseDto<string>>> ChangeNotificationStatusesToReadAsync([FromBody] NotificationReadStatusDto notifications)
        {
            var user = await unitOfWork.UserRepository.GetUserByIdAsync(currentUserAccessor.GetUserId());

            if (user is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }

            await unitOfWork.NotificationRecipientStatusRepository.MarkUserNotificationsAsReadAsync(user.Id, notifications.NotificationIds);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = NotificationMessages.AllAlreadyRead, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = NotificationMessages.AllMarkedRead, Success = true });
        }

        [Authorize(Roles = "Trainer,Client")]
        [HttpGet("gatherLatestUserNotifications")]
        public async Task<ActionResult<ApiResponseDto<List<NotificationResponseDto>>>> GatherLatestUserNotificationsAsync()
        {
            var user = await unitOfWork.UserRepository.GetUserByIdAsync(currentUserAccessor.GetUserId());
            
            if(user is null)
            {
                return NotFound(new ApiResponseDto<List<NotificationResponseDto>> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }

            var latestNotifications = await unitOfWork.NotificationRepository.ReturnLatestUserNotificationDtosAsync(user);

            return Ok(new ApiResponseDto<List<NotificationResponseDto>> { Data = latestNotifications, Message = NotificationMessages.NotificationsLoaded, Success = true });
        }

        [Authorize(Roles = "Trainer,Client")]
        [HttpGet("gatherAllUserNotifications")]
        public async Task<ActionResult<ApiResponseDto<List<NotificationResponseDto>>>> GatherAllUserNotificationsAsync()
        {
            var user = await unitOfWork.UserRepository.GetUserByIdAsync(currentUserAccessor.GetUserId());

            if(user is null)
            {
                return NotFound(new ApiResponseDto<List<NotificationResponseDto>> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }

            var allNotifications = await unitOfWork.NotificationRepository.ReturnAllUserNotificationDtosAsync(user);

            return Ok(new ApiResponseDto<List<NotificationResponseDto>> { Data = allNotifications, Message = NotificationMessages.NotificationsLoaded, Success = true });
        }

        // return set number of new notifications
        [Authorize(Roles = "Trainer,Client")]
        [HttpGet("gatherUnreadUserNotificationCount")]
        public async Task<ActionResult<ApiResponseDto<int?>>> GatherUnreadUserNotificationCountAsync()
        {
            var user = await unitOfWork.UserRepository.GetUserByIdAsync(currentUserAccessor.GetUserId());

            if (user is null)
            {
                return NotFound(new ApiResponseDto<int?> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }

            var unreadNotificationCount = 0;

            unreadNotificationCount = await unitOfWork.NotificationRecipientStatusRepository.GetUnreadUserNotificationCountAsync(user);

            return Ok(new ApiResponseDto<int?> { Data = unreadNotificationCount, Message = NotificationMessages.UnreadCountLoaded, Success = true });
        }

    }
}
