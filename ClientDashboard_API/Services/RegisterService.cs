
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Interfaces.Repositories;
using ClientDashboard_API.Interfaces.Services;
using ClientDashboard_API.Helpers.Messages;
using ClientDashboard_API.Interfaces.Helpers;
using FluentEmail.Core;


namespace ClientDashboard_API.Services
{
    public sealed class RegisterService(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IEmailVerificationService emailVerificationService): IRegisterService
    {

        public async Task<ApiResponseDto<string>> Handle(RegisterDto request)
        {
            if (await unitOfWork.TrainerRepository.DoesEmailExistAsync(request.Email))
            {
                return new ApiResponseDto<string> { Data = null, Message = AccountMessages.EmailAlreadyInUse, Success = false };
            }

            // shouldn't apply to client - since the trainer might have already set up their number
            if(await unitOfWork.TrainerRepository.DoesPhoneNumberExistAsync(request.PhoneNumber))
            {
                return new ApiResponseDto<string> { Data = null, Message = AccountMessages.PhoneNumberAlreadyInUse, Success = false };
            }

            // email / sms verification step

            if (request.Role == Enums.UserRole.Trainer)
            {
                if (!SupportedTimeZones.IsSupported(request.TimeZoneId))
                {
                    return new ApiResponseDto<string> { Data = null, Message = TrainerMessages.SupportedTimeZoneRequired, Success = false };
                }

                var trainer = new Trainer
                {
                    FirstName = request.FirstName,
                    Surname = request.Surname,
                    Role = request.Role,
                    Email = request.Email,
                    PhoneNumber = request.PhoneNumber.Replace(" ", ""),
                    PasswordHash = passwordHasher.Hash(request.Password),
                    TimeZoneId = request.TimeZoneId!
                };

                await unitOfWork.TrainerRepository.AddNewTrainerAsync(trainer);
                // saving the trainer so EF core can auto increment Id that we later retrieve
                await unitOfWork.Complete();

                await emailVerificationService.CreateAndSendVerificationEmailAsync(trainer);

                return new ApiResponseDto<string> { Data = trainer.FirstName, Message = AccountMessages.TrainerRegistered(trainer.FirstName), Success = true };
            }
            else
            {
                // instead of actually creating a new client we will map the provided data over to the identified client upon verifying (via trainer phone number and client name)
                if(request.ClientId != null && request.ClientsTrainerId != null)
                {
                    var result = await MapClientDataUponRegistrationAsync(request);

                    if (!result)
                    {
                        return new ApiResponseDto<string> { Data = "Error", Message = AccountMessages.ClientLinkFailed, Success = false };
                    }
                    else
                    {
                        return new ApiResponseDto<string> { Data = "Success", Message = AccountMessages.RegisteredAsClient, Success = true };
                    }
                }
                return new ApiResponseDto<string> { Data = "Error", Message = AccountMessages.ClientLinkDetailsMissing, Success = false };
            }
        }

        public async Task<bool> MapClientDataUponRegistrationAsync(RegisterDto request)
        {
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByIdAsync(request.ClientsTrainerId ?? 0);
            var client = await unitOfWork.ClientRepository.GetClientByIdAsync(request.ClientId);

            if(trainer == null || client == null)
            {
                return false;
            }

            unitOfWork.ClientRepository.UpdateClientDetailsUponRegisterationAsync(trainer, client, request);
            await unitOfWork.Complete();
            return true;
        }
    }
}
