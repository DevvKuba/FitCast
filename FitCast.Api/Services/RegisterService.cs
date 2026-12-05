using FitCast.Api.DTOs;
using FitCast.Api.Entities;
using FitCast.Api.Enums;
using FitCast.Api.Helpers;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;
using FitCast.Api.Helpers.Messages;
using FitCast.Api.Interfaces.Helpers;


namespace FitCast.Api.Services
{
    public sealed class RegisterService(
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IEmailVerificationService emailVerificationService): IRegisterService
    {
        // Only trainers have accounts, so every registration creates a trainer
        public async Task<ApiResponseDto<string>> Handle(RegisterDto request)
        {
            if (await unitOfWork.TrainerRepository.DoesEmailExistAsync(request.Email))
            {
                return new ApiResponseDto<string> { Data = null, Message = AccountMessages.EmailAlreadyInUse, Success = false };
            }

            if(await unitOfWork.TrainerRepository.DoesPhoneNumberExistAsync(request.PhoneNumber))
            {
                return new ApiResponseDto<string> { Data = null, Message = AccountMessages.PhoneNumberAlreadyInUse, Success = false };
            }

            if (!SupportedTimeZones.IsSupported(request.TimeZoneId))
            {
                return new ApiResponseDto<string> { Data = null, Message = TrainerMessages.SupportedTimeZoneRequired, Success = false };
            }

            var trainer = new Trainer
            {
                FirstName = request.FirstName,
                Surname = request.Surname,
                Role = UserRole.Trainer,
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
    }
}
