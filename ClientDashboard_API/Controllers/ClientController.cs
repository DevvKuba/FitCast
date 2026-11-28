using ClientDashboard_API.Authorization;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Helpers.Messages;
using ClientDashboard_API.Interfaces.Helpers;
using ClientDashboard_API.Interfaces.Repositories;
using ClientDashboard_API.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quartz;
using System.Runtime.CompilerServices;

namespace ClientDashboard_API.Controllers
{
    [Authorize]
    public class ClientController(
        IUnitOfWork unitOfWork,
        IClientBlockTerminationHelper clientBlockTerminator,
        IAuthorizationService authorizationService,
        ICurrentUserAccessor currentUserAccessor
        ) : BaseAPIController
    {

        [Authorize(Roles = "Trainer")]
        [HttpGet("allTrainerClients")]
        public async Task<ActionResult<ApiResponseDto<List<ClientResponseDto>>>> GetTrainerClientsAsync()
        {
            var clients = await unitOfWork.ClientRepository.GetTrainerClientDtosAsync(currentUserAccessor.GetUserId());
            if (!clients.Any())
            {
                return Ok(new ApiResponseDto<List<ClientResponseDto>> { Data = [], Message = ClientMessages.NoClientsFound, Success = true });
            }

            return Ok(new ApiResponseDto<List<ClientResponseDto>> { Data = clients, Message = ClientMessages.ClientsLoaded, Success = true });
        }

        [Authorize(Roles = "Trainer")]
        [HttpGet("getClientById")]
        public async Task<ActionResult<ApiResponseDto<string>>> GetClientByIdAsync([FromQuery] int clientId)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<int> { Data = 0, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = ClientMessages.NotAuthorisedToView, Success = false });
            }

            return Ok(new ApiResponseDto<string> { Data = client.FirstName, Message = ClientMessages.ClientNameLoaded, Success = true });
        }


        /// <summary>
        /// Client method allowing update all client information
        /// </summary>
        [Authorize(Roles = "Trainer")]
        [HttpPut("newClientInformation")]
        public async Task<ActionResult<ApiResponseDto<string>>> ChangeClientInformationAsync([FromBody] ClientUpdateDto updatedClient)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(updatedClient.Id);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = ClientMessages.NotAuthorisedToUpdate, Success = false });
            }

            unitOfWork.ClientRepository.UpdateClientDetailsAsync(client, updatedClient);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = ClientMessages.UpdateFailed(updatedClient.FirstName), Success = false });
            }

            if (client.CurrentBlockSession == client.TotalBlockSessions)
            {
                await clientBlockTerminator.CreateAllAdequateEntityReminderAsync(client);
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = ClientMessages.Updated(updatedClient.FirstName), Success = true });

        }

        /// <summary>
        /// Trainer method for saving their private notes about a client
        /// </summary>
        [Authorize(Roles = "Trainer")]
        [HttpPut("updateClientNotes")]
        public async Task<ActionResult<ApiResponseDto<string>>> UpdateClientNotesAsync([FromBody] ClientNotesUpdateDto notesInfo)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(notesInfo.ClientId);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = ClientMessages.NotAuthorisedToUpdate, Success = false });
            }

            var notesChanged = unitOfWork.ClientRepository.UpdateClientNotes(client, notesInfo.Notes);

            if (notesChanged && !await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = ClientMessages.NotesSaveFailed(client.FirstName), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = ClientMessages.NotesSaved(client.FirstName), Success = true });
        }

        /// <summary>
        /// Client method for removing currently allocated trainer
        /// </summary>
        [Authorize(Roles = "Trainer")]
        [HttpPut("unAssignTrainer")]
        public async Task<ActionResult<ApiResponseDto<string>>> UnAssignCurrentTrainerAsync([FromQuery] int clientId)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = ClientMessages.NotAuthorisedToUnassign, Success = false });
            }

            unitOfWork.ClientRepository.UnassignTrainerAsync(client);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = ClientMessages.UnassignFailed(client.FirstName), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = ClientMessages.Unassigned(client.FirstName), Success = true });
        }

        /// <summary>
        /// Client method for adding a new Client to the database via client object body
        /// </summary>
        [Authorize(Roles = "Trainer")]
        [HttpPost("addNewClient")]
        public async Task<ActionResult<ApiResponseDto<string>>> AddNewClientAsync([FromBody] ClientAddDto newClient)
        {
            await unitOfWork.ClientRepository.AddNewClientUnderTrainerAsync(newClient.FirstName, newClient.TotalBlockSessions, currentUserAccessor.GetUserId());

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = ClientMessages.AddFailed(newClient.FirstName), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = ClientMessages.Added(newClient.FirstName), Success = true });

        }


        /// <summary>
        /// Client method for removing an existing Client from the database via id
        /// </summary>
        [Authorize(Roles = "Trainer")]
        [HttpDelete("removeClientById")]
        public async Task<ActionResult<ApiResponseDto<string>>> RemoveClientByIdAsync([FromQuery] int clientId)
        {
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(clientId);
            if (client is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.ClientNotFound, Success = false });
            }

            var authResult = await authorizationService.AuthorizeAsync(User, client, new ResourceOwnerRequirement());
            if (!authResult.Succeeded)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new ApiResponseDto<string> { Data = null, Message = ClientMessages.NotAuthorisedToRemove, Success = false });
            }

            unitOfWork.ClientRepository.SoftDeleteClientAsync(client);

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = ClientMessages.RemoveFailed(client.FirstName), Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = ClientMessages.Removed(client.FirstName), Success = true });

        }
   
    }
}
