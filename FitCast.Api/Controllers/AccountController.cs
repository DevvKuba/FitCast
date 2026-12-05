using FitCast.Api.DTOs;
using FitCast.Api.Entities;
using FitCast.Api.Helpers;
using FitCast.Api.Helpers.Messages;
using FitCast.Api.Interfaces.Repositories;
using FitCast.Api.Interfaces.Services;
using FitCast.Api.Interfaces.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Reflection.Metadata.Ecma335;

namespace FitCast.Api.Controllers
{
    public class AccountController(
        IUnitOfWork unitOfWork,
        IRegisterService registerService,
        ILoginService loginService,
        IEmailVerificationService emailVerificationService,
        IPasswordResetService passwordResetService,
        IPasswordHasher passwordHasher,
        IVerifyEmail verifyEmail) : BaseAPIController
    {
        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Email)]
        [HttpPost("register")]
        public async Task<ActionResult<ApiResponseDto<string>>> Register([FromBody] RegisterDto registerInfo)
        {
            var response = await registerService.Handle(registerInfo);
            if (!response.Success)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = response.Message, Success = false });
            }

            return Ok(new ApiResponseDto<string> { Data = response.Data, Message = response.Message, Success = true });
        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Auth)]
        [HttpPost("login")]
        public async Task<ActionResult<ApiResponseDto<UserDto>>> Login([FromBody] LoginDto loginInfo)
        {
            var user = await loginService.Handle(loginInfo);

            if (user.Data is null)
            {
                // both error cases return null , response.Message contains specific error message
                return NotFound(new ApiResponseDto<UserDto> { Data = null, Message = user.Message, Success = false });
            }

            return Ok(new ApiResponseDto<UserDto> { Data = user.Data, Message = AccountMessages.LoggedIn, Success = true });

        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Auth)]
        [HttpGet("verify-email/{rawStringToken}", Name = "VerifyEmail")]
        public async Task<ActionResult<ApiResponseDto<string>>> VerifyEmailVerificationTokenAsync(string rawStringToken)
        {
            var tokenHash = TokenGenerator.HashToken(rawStringToken);

            var verificationToken = await unitOfWork.EmailVerificationTokenRepository.GetTokenByTokenHashAsync(tokenHash);

            if(verificationToken is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = AccountMessages.VerificationTokenNotFound, Success = false});
            }
            
            bool success = await verifyEmail.Handle(verificationToken.Id);

            if (!success)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = AccountMessages.VerificationTokenExpired, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = AccountMessages.EmailVerified, Success = true });
        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Email)]
        [HttpPost("resendVerificationEmail")]
        public async Task<ActionResult<ApiResponseDto<string>>> ResendEmailVerificationForTrainerAsync([FromQuery] string userEmail)
        {
            // check if user is a registered trainer
            var trainer = await unitOfWork.TrainerRepository.GetTrainerByEmailAsync(userEmail);

            if (trainer is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }

            if(trainer.EmailVerified)
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = AccountMessages.EmailAlreadyVerified, Success = false });
            }

            await emailVerificationService.CreateAndSendVerificationEmailAsync(trainer);
            return Ok(new ApiResponseDto<string> { Data = null, Message = AccountMessages.VerificationEmailSent, Success = true});
        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Email)]
        [HttpPost("sendPasswordResetEmail")]
        public async Task<ActionResult<ApiResponseDto<string>>> SendPasswordResetEmailForUserAsync([FromQuery] string userEmail)
        {
            // get user by email
            var user = await unitOfWork.UserRepository.GetUserByEmailAsync(userEmail);

            if (user is null)
            {
                return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.UserNotFound, Success = false });
            }

            await passwordResetService.CreateAndSendPasswordResetEmailAsync(user);

            return Ok(new ApiResponseDto<string> { Data = null, Message = AccountMessages.PasswordResetEmailSent, Success = true });
        }

        [AllowAnonymous]
        [EnableRateLimiting(RateLimitPolicies.Auth)]
        [HttpPut("changeUserPassword")]
        public async Task<ActionResult<ApiResponseDto<string>>> ChangeUserPasswordAsync([FromBody] PasswordResetDto passwordResetDetails)
        {
            var tokenHash = TokenGenerator.HashToken(passwordResetDetails.RawToken);

            var token = await unitOfWork.PasswordResetTokenRepository.GetTokenByTokenHashAsync(tokenHash);

            if (token is null) return NotFound(new ApiResponseDto<string> { Data = null, Message = AccountMessages.ResetTokenNotFound, Success = false });

            var user = await unitOfWork.UserRepository.GetUserByIdAsync(token.UserId);

            if (user is null) return NotFound(new ApiResponseDto<string> { Data = null, Message = CommonMessages.UserNotFound, Success = false });

            bool isNewPasswordEqualToOld = passwordHasher.Verify(passwordResetDetails.NewPassword, user.PasswordHash!);

            if (isNewPasswordEqualToOld)
            {
                return BadRequest( new ApiResponseDto<string> { Data = null, Message = AccountMessages.NewPasswordMatchesCurrent, Success = false });
            }

            if (!token.IsValid()) return BadRequest(new ApiResponseDto<string> { Data = null, Message = AccountMessages.ResetTokenInvalid, Success = false });

            unitOfWork.UserRepository.ChangeUserPassword(user, passwordResetDetails.NewPassword);

            token.Consume();

            if (!await unitOfWork.Complete())
            {
                return BadRequest(new ApiResponseDto<string> { Data = null, Message = AccountMessages.PasswordUpdateFailed, Success = false });
            }
            return Ok(new ApiResponseDto<string> { Data = null, Message = AccountMessages.PasswordChanged, Success = true });
        }
    }
}
