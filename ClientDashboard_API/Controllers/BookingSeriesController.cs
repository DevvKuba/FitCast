using AutoMapper;
using ClientDashboard_API.Authorization;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Helpers.Messages;
using ClientDashboard_API.Interfaces.Helpers;
using ClientDashboard_API.Interfaces.Repositories;
using ClientDashboard_API.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientDashboard_API.Controllers
{
    [Authorize(Roles = "Trainer")]
    public class BookingSeriesController(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserAccessor currentUserAccessor,
        IAuthorizationService authorizationService,
        IBookingMaterializationService materializationService
        ) : BaseAPIController
    {
        /// <summary>
        /// Trainer method retrieving all of their booking series
        /// </summary>
        [HttpGet("getTrainerBookingSeries")]
        public async Task<ActionResult<ApiResponseDto<List<BookingSeriesDto>>>> GetTrainerBookingSeriesAsync()
        {
            var bookingSeries = await unitOfWork.BookingSeriesRepository.GetTrainerBookingSeriesDtosAsync(currentUserAccessor.GetUserId());

            return Ok(new ApiResponseDto<List<BookingSeriesDto>> { Data = bookingSeries, Message = BookingMessages.SeriesLoaded, Success = true });
        }

        /// <summary>
        /// Trainer method retrieving a single booking series, e.g. when a series slot is selected on the calendar
        /// </summary>
        [HttpGet("getBookingSeriesById")]
        public async Task<ActionResult<ApiResponseDto<BookingSeriesDto>>> GetBookingSeriesByIdAsync([FromQuery] int bookingSeriesId)
        {
            var bookingSeries = await unitOfWork.BookingSeriesRepository.GetTrainerBookingSeriesDtoByIdAsync(currentUserAccessor.GetUserId(), bookingSeriesId);

            if (bookingSeries is null)
            {
                return NotFound(new ApiResponseDto<BookingSeriesDto> { Data = null, Message = BookingMessages.SeriesNotFound, Success = false });
            }

            return Ok(new ApiResponseDto<BookingSeriesDto> { Data = bookingSeries, Message = BookingMessages.SeriesLoaded, Success = true });
        }

        /// <summary>
        /// Trainer method creating a new booking series, materializing its initial session slots
        /// </summary>
        [HttpPost("createBookingSeries")]
        public async Task<ActionResult<ApiResponseDto<string>>> CreateBookingSeriesAsync([FromBody] BookingSeriesCreateDto bookingSeriesDetails)
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(bookingSeriesDetails.ClientId);

            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SeriesClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());

            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = BookingMessages.NotAuthorisedToCreateSeries, Success = false });
            }

            var unmaterializedSeries = await unitOfWork.BookingSeriesRepository.CreateBookingSeriesUnderTrainerAsync(trainer, bookingSeriesDetails);

            await materializationService.MaterializeBookingSeriesAsync(unmaterializedSeries);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SeriesCreateFailed(bookingSeriesDetails.Title), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SeriesCreated(bookingSeriesDetails.Title), Success = true });

        }

        /// <summary>
        /// Trainer method updating an existing booking series' details and start date/time.
        /// Changes take effect from the new start date: future Scheduled slots from then on are removed and re-materialized
        /// </summary>
        [HttpPut("updateBookingSeries")]
        public async Task<ActionResult<ApiResponseDto<string>>> UpdateBookingSeriesAsync([FromQuery] int bookingSeriesId, [FromBody] BookingSeriesUpdateDto updatedBookingSeries)
        {
            // trainer included - slot times are converted using the trainer's TimeZoneId
            var bookingSeries = await unitOfWork.BookingSeriesRepository.GetBookingSeriesByIdWithTrainer(currentUserAccessor.GetUserId(), bookingSeriesId);

            if (bookingSeries is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SeriesNotFound, Success = false });
            }

            unitOfWork.BookingSeriesRepository.UpdateBookingSeriesAndResetMaterializedUntil(bookingSeries, updatedBookingSeries);

            var tz = TimeZoneInfo.FindSystemTimeZoneById(bookingSeries.Trainer.TimeZoneId);
            var cutOffUtc = TimeZoneInfo.ConvertTimeToUtc(updatedBookingSeries.StartDate.ToDateTime(TimeOnly.MinValue), tz);
            if (cutOffUtc < DateTime.UtcNow) cutOffUtc = DateTime.UtcNow;

            await unitOfWork.BookedSessionSlotRepository.RemoveBookedSessionSlotsAtCutOffDateAsync(bookingSeries.Id, cutOffUtc);

            await materializationService.MaterializeBookingSeriesAsync(bookingSeries);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SeriesUpdateFailed(bookingSeries.Title), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = BookingMessages.SeriesUpdated(bookingSeries.Title), Success = true });
        }

        /// <summary>
        /// Trainer method deleting a booking series. Its upcoming scheduled slots are removed,
        /// while past slots are kept as one-off sessions so the trainer's history stays intact
        /// </summary>
        [HttpDelete("deleteBookingSeries")]
        public async Task<ActionResult<ApiResponseDto<bool>>> DeleteBookingSeriesAsync([FromQuery] int bookingSeriesId)
        {
            var bookingSeries = await unitOfWork.BookingSeriesRepository.GetTrainerBookingSeriesByIdAsync(currentUserAccessor.GetUserId(), bookingSeriesId);

            if (bookingSeries is null)
            {
                return NotFound(new ApiResponseDto<bool> { Data = false, Message = BookingMessages.SeriesNotFound, Success = false });
            }

            await unitOfWork.BookedSessionSlotRepository.RemoveBookedSessionSlotsAtCutOffDateAsync(bookingSeries.Id, DateTime.UtcNow);

            unitOfWork.BookingSeriesRepository.DeleteBookingSeries(bookingSeries);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<bool> { Data = false, Message = BookingMessages.SeriesDeleteFailed(bookingSeries.Title), Success = false });
            }
            return Ok(new ApiResponseDto<bool> { Data = true, Message = BookingMessages.SeriesDeleted(bookingSeries.Title), Success = true });
        }
    }
}
