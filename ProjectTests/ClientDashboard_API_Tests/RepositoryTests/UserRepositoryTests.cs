using AutoMapper;
using ClientDashboard_API.Data;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Interfaces.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ClientDashboard_API_Tests.RepositoryTests
{
    public class UserRepositoryTests
    {
        private readonly DataContext _context;
        private readonly UserRepository _userRepository;
        private readonly UnitOfWork _unitOfWork;

        public UserRepositoryTests()
        {
            var testUnitOfWork = new TestUnitOfWork();
            _context = testUnitOfWork.context;
            _userRepository = testUnitOfWork.userRepository;
            _unitOfWork = testUnitOfWork.unitOfWork;
        }

        [Fact]
        public async Task TestGetUserByEmailForTrainerAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Email = "john@example.com",
                Role = UserRole.Trainer
            };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var user = await _userRepository.GetUserByEmailAsync("john@example.com");

            Assert.NotNull(user);
            Assert.Equal("john@example.com", user.Email);
            Assert.Equal("john", user.FirstName);
            Assert.Equal(UserRole.Trainer, user.Role);
            Assert.IsType<Trainer>(user);
        }

        [Fact]
        public async Task TestGetUserByEmailReturnsNullForNonExistentEmailAsync()
        {
            var user = await _userRepository.GetUserByEmailAsync("nonexistent@example.com");

            Assert.Null(user);
        }

        [Fact]
        public async Task TestGetUserByEmailReturnsCorrectUserWhenMultipleUsersExistAsync()
        {
            var trainer = new Trainer
            {
                FirstName = "john",
                Surname = "doe",
                Email = "john@example.com",
                Role = UserRole.Trainer
            };
            var otherTrainer = new Trainer
            {
                FirstName = "rob",
                Surname = "smith",
                Email = "rob@example.com",
                Role = UserRole.Trainer
            };
            await _context.Trainer.AddRangeAsync(trainer, otherTrainer);
            await _unitOfWork.Complete();

            var trainerUser = await _userRepository.GetUserByEmailAsync("john@example.com");
            var otherTrainerUser = await _userRepository.GetUserByEmailAsync("rob@example.com");

            Assert.NotNull(trainerUser);
            Assert.NotNull(otherTrainerUser);
            Assert.Equal(trainer.Id, trainerUser.Id);
            Assert.Equal(otherTrainer.Id, otherTrainerUser.Id);
            Assert.IsType<Trainer>(trainerUser);
            Assert.IsType<Trainer>(otherTrainerUser);
        }
    }
}

