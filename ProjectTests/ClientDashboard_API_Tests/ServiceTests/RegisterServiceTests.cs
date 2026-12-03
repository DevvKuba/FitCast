using AutoMapper;
using ClientDashboard_API.Data;
using ClientDashboard_API.Helpers.Messages;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Interfaces.Services;
using ClientDashboard_API.Interfaces.Helpers;
using ClientDashboard_API.Services;
using Microsoft.EntityFrameworkCore;

namespace ClientDashboard_API_Tests.ServiceTests
{
    // Fake email verification service for testing
    public class FakeEmailVerificationService : IEmailVerificationService
    {
        public List<string> SentEmails { get; } = new();
        public List<int> TrainerIdsProcessed { get; } = new();

        public Task CreateAndSendVerificationEmailAsync(Trainer trainer)
        {
            SentEmails.Add(trainer.Email);
            TrainerIdsProcessed.Add(trainer.Id);
            return Task.CompletedTask;
        }

        public Task<ApiResponseDto<string>> ProcessVerificationTokenAsync(string token)
        {
            throw new NotImplementedException();
        }

        public Task ResendVerificationEmailAsync(string email)
        {
            SentEmails.Add(email);
            return Task.CompletedTask;
        }
    }

    public class RegisterServiceTests
    {
        private readonly IPasswordHasher _passwordHasher;
        private readonly DataContext _context;
        private readonly UnitOfWork _unitOfWork;
        private readonly FakeEmailVerificationService _emailVerificationService;
        private readonly RegisterService _registerService;

        public RegisterServiceTests()
        {
            var testUnitOfWork = new TestUnitOfWork();
            _passwordHasher = testUnitOfWork.passwordHasher;
            _context = testUnitOfWork.context;
            _unitOfWork = testUnitOfWork.unitOfWork;

            _emailVerificationService = new FakeEmailVerificationService();
            _registerService = new RegisterService(_unitOfWork, _passwordHasher, _emailVerificationService);
        }

        [Fact]
        public async Task TestRegisterServiceHandleSuccessfulTrainerRegistrationAsync()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                FirstName = "john",
                Surname = "doe",
                Email = "john.doe@example.com",
                PhoneNumber = "+1234567890",
                Password = "SecurePassword123!",
                ConfirmPassword = "SecurePassword123!",
                TimeZoneId = SupportedTimeZones.London
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Success);
            Assert.Equal(AccountMessages.TrainerRegistered("john"), result.Message);
            Assert.Equal("john", result.Data);

            var trainer = await _unitOfWork.TrainerRepository.GetTrainerByEmailAsync(registerDto.Email);
            Assert.NotNull(trainer);
            Assert.Equal("john", trainer.FirstName);
            Assert.Equal("doe", trainer.Surname);
            Assert.Equal("+1234567890", trainer.PhoneNumber); // Spaces removed
            Assert.Equal(UserRole.Trainer, trainer.Role);
            Assert.True(_passwordHasher.Verify(registerDto.Password, trainer.PasswordHash!));

            // Verify email verification was sent
            Assert.Single(_emailVerificationService.SentEmails);
            Assert.Contains(registerDto.Email, _emailVerificationService.SentEmails);
        }

        [Fact]
        public async Task TestRegisterServiceHandleRemovesSpacesFromPhoneNumberAsync()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                FirstName = "jane",
                Surname = "smith",
                Email = "jane.smith@example.com",
                PhoneNumber = "+1 234 567 8900", // With spaces
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                TimeZoneId = SupportedTimeZones.London
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.True(result.Success);

            var trainer = await _unitOfWork.TrainerRepository.GetTrainerByEmailAsync(registerDto.Email);
            Assert.NotNull(trainer);
            Assert.Equal("+12345678900", trainer.PhoneNumber); // Spaces removed
        }

        [Fact]
        public async Task TestRegisterServiceHandleReturnsErrorWhenEmailAlreadyExistsAsync()
        {
            // Arrange
            var existingTrainer = new Trainer
            {
                FirstName = "existing",
                Surname = "user",
                Email = "duplicate@example.com",
                PhoneNumber = "+1111111111",
                Role = UserRole.Trainer,
                PasswordHash = _passwordHasher.Hash("Password123!")
            };
            await _context.Trainer.AddAsync(existingTrainer);
            await _unitOfWork.Complete();

            var registerDto = new RegisterDto
            {
                FirstName = "new",
                Surname = "user",
                Email = "duplicate@example.com", // Duplicate email
                PhoneNumber = "+2222222222",
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                TimeZoneId = SupportedTimeZones.London
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Success);
            Assert.Equal(AccountMessages.EmailAlreadyInUse, result.Message);
            Assert.Null(result.Data);
        }

        [Fact]
        public async Task TestRegisterServiceHandleReturnsErrorWhenPhoneNumberAlreadyExistsAsync()
        {
            // Arrange
            var existingTrainer = new Trainer
            {
                FirstName = "existing",
                Surname = "user",
                Email = "user1@example.com",
                PhoneNumber = "+1234567890",
                Role = UserRole.Trainer,
                PasswordHash = _passwordHasher.Hash("Password123!")
            };
            await _context.Trainer.AddAsync(existingTrainer);
            await _unitOfWork.Complete();

            var registerDto = new RegisterDto
            {
                FirstName = "new",
                Surname = "user",
                Email = "user2@example.com",
                PhoneNumber = "+1234567890", // Duplicate phone number
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                TimeZoneId = SupportedTimeZones.London
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.Success);
            Assert.Equal(AccountMessages.PhoneNumberAlreadyInUse, result.Message);
            Assert.Null(result.Data);
        }

        [Fact]
        public async Task TestRegisterServiceHashesPasswordCorrectlyAsync()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                FirstName = "password",
                Surname = "test",
                Email = "password.test@example.com",
                PhoneNumber = "+5555555555",
                Password = "MySecurePassword456!",
                ConfirmPassword = "MySecurePassword456!",
                TimeZoneId = SupportedTimeZones.London
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.True(result.Success);

            var trainer = await _unitOfWork.TrainerRepository.GetTrainerByEmailAsync(registerDto.Email);
            Assert.NotNull(trainer);
            Assert.NotNull(trainer.PasswordHash);
            Assert.NotEqual(registerDto.Password, trainer.PasswordHash); // Password should be hashed, not stored as plain text
            Assert.True(_passwordHasher.Verify(registerDto.Password, trainer.PasswordHash)); // Verify hash is correct
        }

        [Fact]
        public async Task TestRegisterServiceSetsEmailVerifiedToFalseForNewTrainerAsync()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                FirstName = "verify",
                Surname = "test",
                Email = "verify.test@example.com",
                PhoneNumber = "+4444444444",
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                TimeZoneId = SupportedTimeZones.London
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.True(result.Success);

            var trainer = await _unitOfWork.TrainerRepository.GetTrainerByEmailAsync(registerDto.Email);
            Assert.NotNull(trainer);
            Assert.False(trainer.EmailVerified); // Should be false initially
        }

        [Fact]
        public async Task TestRegisterServiceStoresProvidedTimeZoneForTrainerAsync()
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                FirstName = "zone",
                Surname = "test",
                Email = "zone.test@example.com",
                PhoneNumber = "+3333333333",
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                TimeZoneId = SupportedTimeZones.Warsaw
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.True(result.Success);

            var trainer = await _unitOfWork.TrainerRepository.GetTrainerByEmailAsync(registerDto.Email);
            Assert.NotNull(trainer);
            Assert.Equal(SupportedTimeZones.Warsaw, trainer.TimeZoneId);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Europe/Prague")]
        [InlineData("GMT Standard Time")]
        public async Task TestRegisterServiceRejectsTrainerWithMissingOrUnsupportedTimeZoneAsync(string? timeZoneId)
        {
            // Arrange
            var registerDto = new RegisterDto
            {
                FirstName = "nozone",
                Surname = "test",
                Email = "nozone.test@example.com",
                PhoneNumber = "+2222222222",
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                TimeZoneId = timeZoneId
            };

            // Act
            var result = await _registerService.Handle(registerDto);

            // Assert
            Assert.False(result.Success);
            Assert.Equal(TrainerMessages.SupportedTimeZoneRequired, result.Message);
            Assert.Null(await _unitOfWork.TrainerRepository.GetTrainerByEmailAsync(registerDto.Email));
            Assert.Empty(_emailVerificationService.SentEmails);
        }
    }
}

