using AutoMapper;
using ClientDashboard_API.Authorization;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Helpers.Messages;
using ClientDashboard_API.Interfaces.Helpers;
using ClientDashboard_API.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientDashboard_API.Controllers
{
    [Authorize(Roles = "Trainer")]
    public class BookedSessionSlotController(
        IUnitOfWork unitOfWork,
        IMapper mapper, 
        ICurrentUserAccessor currentUserAccessor,
        IAuthorizationService authorizationService) : BaseAPIController
    {
        /// <summary>
        /// Trainer method retrieving their booked session slots starting within the given UTC window (the calendar's visible range)
        /// </summary>
        [HttpGet("getTrainerBookedSessionSlots")]
        public async Task<ActionResult<ApiResponseDto<List<BookedSessionSlotViewDto>>>> GetBookingSessionSlotsForTrainerAsync([FromQuery] DateTime fromUtc, [FromQuery] DateTime toUtc)
        {
            // a trailing Z binds as UTC, without one the server would have to guess the zone
            if (fromUtc.Kind != DateTimeKind.Utc || toUtc.Kind != DateTimeKind.Utc)
            {
                return BadRequest(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = null, Message = BookingMessages.RangeMustBeUtc, Success = false });
            }

            if (toUtc <= fromUtc)
            {
                return BadRequest(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = null, Message = BookingMessages.RangeEndBeforeStart, Success = false });
            }

            if ((toUtc - fromUtc).TotalDays > BookedSessionSlotHelper.MaxRangeDays)
            {
                return BadRequest(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = null, Message = BookingMessages.RangeTooLong, Success = false });
            }

            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            var bookedSessionSlots = await unitOfWork.BookedSessionSlotRepository.GetTrainerBookedSessionSlotsInRangeAsync(trainer.Id, fromUtc, toUtc);

            return Ok(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = bookedSessionSlots, Message = BookingMessages.SessionsLoaded, Success = true });
        }

        /// <summary>
        /// Trainer method updating the details of a single booked session slot
        /// </summary>
        [HttpPut("updateBookedSessionSlot")]
        public async Task<ActionResult<ApiResponseDto<string>>> UpdateBookingSessionSlotForTrainerAsync([FromQuery] int bookedSessionSlotId, [FromBody] BookedSessionSlotDto newBookedSessionSlot)
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            var bookedSessionSlot = await unitOfWork.BookedSessionSlotRepository.GetTrainerBookedSessionSlotByIdAsync(trainer.Id, bookedSessionSlotId);

            if (bookedSessionSlot is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionNotFound, Success = false });
            }

            if (bookedSessionSlot.Status == SessionStatus.Synced)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SyncedSession, Success = false });
            }

            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(newBookedSessionSlot.ClientId);

            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());

            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = BookingMessages.NotAuthorisedToBook, Success = false });
            }

            unitOfWork.BookedSessionSlotRepository.UpdateBookedSessionSlot(bookedSessionSlot, newBookedSessionSlot);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionUpdateFailed(client.FirstName), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionUpdated(client.FirstName), Success = true });
        }

        /// <summary>
        /// Trainer method adding a standalone booked session slot, not tied to a booking series
        /// </summary>
        [HttpPost("addBookedSessionSlot")]
        public async Task<ActionResult<ApiResponseDto<string>>> AddBookedSessionSlotAsync([FromBody] BookedSessionSlotDto bookedSessionSlotDetails)
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(bookedSessionSlotDetails.ClientId);

            if(client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());

            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = BookingMessages.NotAuthorisedToBook, Success = false });
            }

            await unitOfWork.BookedSessionSlotRepository.AddBookingSlotForTrainerAsync(trainer, bookedSessionSlotDetails);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionBookFailed(client.FirstName), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionBooked(client.FirstName), Success = true });
        }

        /// <summary>
        /// Trainer method deleting a single booked session slot
        /// </summary>
        [HttpDelete("deleteBookedSessionSlot")]
        public async Task<ActionResult<ApiResponseDto<string>>> DeleteBookedSessionSlotAsync([FromQuery] int bookedSessionSlotId)
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            var bookedSessionSlot = await unitOfWork.BookedSessionSlotRepository.GetTrainerBookedSessionSlotByIdAsync(trainer.Id, bookedSessionSlotId);

            if(bookedSessionSlot is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionNotFound, Success = false });
            }

            if (bookedSessionSlot.Status == SessionStatus.Synced)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SyncedSession, Success = false });
            }

            unitOfWork.BookedSessionSlotRepository.RemoveBookedSessionSlot(bookedSessionSlot);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionRemoveFailed, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionRemoved, Success = true });
        }

        /// <summary>
        /// Trainer method cancelling a booked session slot, or restoring a cancelled one back to scheduled
        /// </summary>
        [HttpPut("setBookedSessionSlotCancelled")]
        public async Task<ActionResult<ApiResponseDto<string>>> SetBookedSessionSlotCancelledAsync([FromQuery] int bookedSessionSlotId, [FromQuery] bool cancelled)
        {
            var bookedSessionSlot = await unitOfWork.BookedSessionSlotRepository.GetTrainerBookedSessionSlotByIdAsync(currentUserAccessor.GetUserId(), bookedSessionSlotId);

            if (bookedSessionSlot is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SessionNotFound, Success = false });
            }

            if (bookedSessionSlot.Status == SessionStatus.Synced)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SyncedSession, Success = false });
            }

            if (cancelled)
            {
                bookedSessionSlot.Status = SessionStatus.Cancelled;
            }
            else if (bookedSessionSlot.Status == SessionStatus.Cancelled)
            {
                bookedSessionSlot.Status = SessionStatus.Scheduled;
            }

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.CancellationFailed, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = cancelled ? BookingMessages.SessionCancelled : BookingMessages.SessionRestored, Success = true });
        }

        /// <summary>
        /// Trainer method listing a client's non-cancelled sessions on a date in the trainer's time zone,
        /// so adding a workout by hand can warn about a session that will already be synced
        /// </summary>
        [HttpGet("getClientSessionsOnDate")]
        public async Task<ActionResult<ApiResponseDto<List<BookedSessionSlotViewDto>>>> GetClientSessionsOnDateAsync([FromQuery] int clientId, [FromQuery] DateOnly date)
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            if (!trainer.CalendarSyncEnabled)
            {
                return Ok(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = [], Message = BookingMessages.CalendarSyncOff, Success = true });
            }

            var tz = TimeZoneInfo.FindSystemTimeZoneById(trainer.TimeZoneId);
            var dayStartUtc = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), tz);
            var dayEndUtc = TimeZoneInfo.ConvertTimeToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue), tz);

            var sessions = await unitOfWork.BookedSessionSlotRepository.GetClientActiveSlotsInRangeAsync(trainer.Id, clientId, dayStartUtc, dayEndUtc);

            return Ok(new ApiResponseDto<List<BookedSessionSlotViewDto>> { Data = sessions, Message = BookingMessages.SessionsLoaded, Success = true });
        }
    }
}
