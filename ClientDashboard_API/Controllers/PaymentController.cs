using ClientDashboard_API.Authorization;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Helpers.Messages;
using ClientDashboard_API.Interfaces.Repositories;
using ClientDashboard_API.Interfaces.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using System.Runtime.CompilerServices;

namespace ClientDashboard_API.Controllers
{
    [Authorize]
    public class PaymentController(
        IUnitOfWork unitOfWork,
        IAuthorizationService authorizationService,
        ICurrentUserAccessor currentUserAccessor
        ) : BaseAPIController
    {

        [Authorize(Roles = "Client")]
        [HttpGet("getClientSpecificPayments")]
        public async Task<ActionResult<ApiResponseDto<List<PaymentResponseDto>>>> GetClientPaymentsAsync([FromQuery] int clientId)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = PaymentMessages.NotAuthorisedToView, Success = false });
            }

            var clientPayments = await unitOfWork.PaymentRepository.GetClientPaymentDtosAsync(client.Id);

            return Ok(new ApiResponseDto<List<PaymentResponseDto>> { Data = clientPayments, Message = PaymentMessages.PaymentsLoaded, Success = true });

        }

        [Authorize(Roles = "Trainer")]
        [HttpGet("getAllTrainerPayments")]
        public async Task<ActionResult<ApiResponseDto<List<PaymentResponseDto>>>> GetTrainerPaymentsAsync()
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());
            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }
            var trainerPayments = await unitOfWork.PaymentRepository.GetTrainerPaymentDtosAsync(trainer.Id);

            return  Ok(new ApiResponseDto<List<PaymentResponseDto>> { Data = trainerPayments, Message = PaymentMessages.PaymentsLoaded, Success = true });

        }

        [Authorize(Roles = "Trainer")]
        [HttpPut("updateExistingPayment")]
        public async Task<ActionResult<ApiResponseDto<string>>> UpdatePaymentInformationAsync([FromBody] PaymentUpdateRequestDto paymentRequestInfo)
        {
            var payment = await unitOfWork.PaymentRepository.GetPaymentWithClientByIdAsync(paymentRequestInfo.Id);

            if (payment is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.PaymentNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, payment, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = PaymentMessages.NotAuthorisedToUpdate, Success = false });
            }

            if (payment.Client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            unitOfWork.PaymentRepository.UpdatePaymentDetails(payment, paymentRequestInfo);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.UpdateFailed, Success = false });
            }
            // we are returning payment within trainer or client
            return Ok(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.Updated(payment.Client!.FirstName), Success = true });
        }

        [Authorize(Roles = "Trainer")]
        [HttpPut("updateAllPaymentVisibilityStatusses")]
        public async Task<ActionResult<ApiResponseDto<string>>> UpdateTrainersPaymentVisibilityStatussesAsync()
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            await unitOfWork.PaymentRepository.UpdateAllTrainerPaymentsToVisibleStatusAsync(trainer);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.ShowAllFailed, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.AllPaymentsShown, Success = true });
        }

        [Authorize(Roles = "Trainer")]
        [HttpPost("addPayment")]
        public async Task<ActionResult<ApiResponseDto<string>>> AddNewTrainerPaymentAsync([FromBody] PaymentAddDto paymentInfo)
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(currentUserAccessor.GetUserId());
            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(paymentInfo.ClientId);
            if (client == null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = PaymentMessages.NotAuthorisedToAdd, Success = false });
            }

            await unitOfWork.PaymentRepository.AddNewPaymentAsync(trainer, client, paymentInfo.NumberOfSessions, paymentInfo.Amount, DateOnly.Parse(paymentInfo.PaymentDate), paymentInfo.Confirmed);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.AddFailed, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.Added(client.FirstName, paymentInfo.Amount, trainer.DefaultCurrency ?? ""), Success = true });

        }

        [Authorize(Roles = "Trainer")]
        [HttpPut("deletePayment")]
        public async Task<ActionResult<ApiResponseDto<string>>> DeleteTrainerPaymentAsync([FromQuery] int paymentId)
        {
            var payment = await unitOfWork.PaymentRepository.GetPaymentWithRelatedEntitiesById(paymentId);

            if (payment is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.PaymentNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, payment, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = PaymentMessages.NotAuthorisedToRemove, Success = false });
            }

            unitOfWork.PaymentRepository.DisablePaymentVisibility(payment);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.RemoveFailed, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = PaymentMessages.Removed(payment.Client!.FirstName), Success = true });
        }

        [Authorize(Roles = "Trainer")]
        [HttpPut("filterClientPayments")]
        public async Task<ActionResult<ApiResponseDto<int?>>> FilterClientPaymentsAsync()
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerWithClientsByIdAsync(currentUserAccessor.GetUserId());

            if(trainer is null)
            {
                return NotFound(new ApiResponseDto<int?> { Data = null, Message = CommonMessages.TrainerNotFound, Success = false });
            }

            var trainerDeletedClients = await unitOfWork.TrainerRepository.GatherDeletedTrainerClientsByTrainerIdAsync(trainer.Id);

            var filteredPaymentCount = await unitOfWork.PaymentRepository.FilterOldClientPaymentsAsync(trainerDeletedClients);

            if(filteredPaymentCount == 0)
            {
                return Ok(new ApiResponseDto<int?> { Data = 0, Message = PaymentMessages.NoOldPaymentsToFilter, Success = true });
            }

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<int?> { Data = null, Message = PaymentMessages.FilterFailed, Success = false });
            }
            return Ok(new ApiResponseDto<int?> { Data = filteredPaymentCount, Message = PaymentMessages.OldPaymentsFiltered(filteredPaymentCount), Success = true });

        }
    }
}
