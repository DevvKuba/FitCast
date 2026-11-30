using AutoMapper;
using ClientDashboard_API.Authorization;
using ClientDashboard_API.Controllers;
using ClientDashboard_API.Data;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Enums;
using ClientDashboard_API.Helpers;
using ClientDashboard_API.Interfaces.Services;
using ClientDashboard_API.Interfaces.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClientDashboard_API_Tests.ControllerTests
{
    public class ClientControllerTests
    {
        private readonly DataContext _context;
        private readonly INotificationService _fakeNotificationService;
        private readonly IAutoPaymentCreationService _fakeAutoPaymentService;
        private readonly IClientBlockTerminationHelper _fakeClientBlockTerminator;
        private readonly UnitOfWork _unitOfWork;
        private readonly ClientController _clientController;
        private readonly FakeHttpContextAccessor _httpContextAccessor;

        public ClientControllerTests()
        {
            var testUnitOfWork = new TestUnitOfWork();
            _context = testUnitOfWork.context;
            _unitOfWork = testUnitOfWork.unitOfWork;

            _fakeNotificationService = new FakeNotificationService();
            _fakeAutoPaymentService = new FakeAutoPaymentCreationService();
            _fakeClientBlockTerminator = new ClientBlockTerminationHelper(_fakeNotificationService, _fakeAutoPaymentService);

            var (authorizationService, currentUserAccessor, httpContextAccessor) =
                TestAuthHelpers.CreateAuthInfrastructure(new ClientOwnershipHandler());
            _httpContextAccessor = httpContextAccessor;

            _clientController = new ClientController(_unitOfWork, _fakeClientBlockTerminator, authorizationService, currentUserAccessor);
            TestAuthHelpers.AttachHttpContext(_clientController, _httpContextAccessor);
        }

        private void AuthenticateAsTrainer(int trainerId) => TestAuthHelpers.SetCurrentUser(_httpContextAccessor, "Trainer", trainerId);

        [Fact]
        public async Task TestGetTrainerClientsReturnsClientsSuccessfullyAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client1 = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            var client2 = new Client { FirstName = "bob", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 3, TotalBlockSessions = 12 };
            await _context.Client.AddRangeAsync(client1, client2);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.GetTrainerClientsAsync();
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<List<ClientResponseDto>>;

            Assert.NotNull(response);
            Assert.True(response.Success);
            Assert.Equal(2, response.Data!.Count);
            Assert.Contains(response.Data, c => c.FirstName == "alice" && c.TotalBlockSessions == 8);
        }

        [Fact]
        public async Task TestGetTrainerClientsReturnsEmptyListWhenNoClientsAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.GetTrainerClientsAsync();
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<List<ClientResponseDto>>;

            Assert.NotNull(response);
            Assert.True(response.Success);
            Assert.Empty(response.Data!);
        }


        [Fact]
        public async Task TestGetClientByIdReturnsClientSuccessfullyAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.GetClientByIdAsync(client.Id);
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.True(response.Success);
            Assert.Equal("alice", response.Data);
        }

        [Fact]
        public async Task TestGetClientByIdReturnsNotFoundForNonExistentClientAsync()
        {
            var result = await _clientController.GetClientByIdAsync(999);
            var notFoundResult = result.Result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ApiResponseDto<int>;

            Assert.NotNull(response);
            Assert.False(response.Success);
        }

        [Fact]
        public async Task TestGetClientByIdReturnsForbiddenForNonOwningTrainerAsync()
        {
            var owningTrainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "Jane", Surname = "Smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(owningTrainer, otherTrainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = owningTrainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(otherTrainer.Id);
            var result = await _clientController.GetClientByIdAsync(client.Id);
            var forbiddenResult = result.Result as ObjectResult;
            var response = forbiddenResult!.Value as ApiResponseDto<string>;

            Assert.Equal(StatusCodes.Status403Forbidden, forbiddenResult.StatusCode);
            Assert.NotNull(response);
            Assert.False(response.Success);
        }

        [Fact]
        public async Task TestUpdateClientNotesSavesTrimmedNotesAndReturnsThemWithTheRosterAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.UpdateClientNotesAsync(new ClientNotesUpdateDto { ClientId = client.Id, Notes = "  Left knee injury, avoid lunges  " });
            var response = (result.Result as OkObjectResult)!.Value as ApiResponseDto<string>;

            Assert.True(response!.Success);
            Assert.Equal("Alice's notes saved.", response.Message);
            Assert.Equal("Left knee injury, avoid lunges", (await _context.Client.FindAsync(client.Id))!.Notes);

            var roster = ((await _clientController.GetTrainerClientsAsync()).Result as OkObjectResult)!.Value as ApiResponseDto<List<ClientResponseDto>>;
            Assert.Equal("Left knee injury, avoid lunges", roster!.Data!.Single().Notes);
        }

        [Fact]
        public async Task TestUpdateClientNotesSucceedsWhenTheNotesAreUnchangedAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8, Notes = "Goal: 5k run" };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.UpdateClientNotesAsync(new ClientNotesUpdateDto { ClientId = client.Id, Notes = "Goal: 5k run " });

            Assert.IsType<OkObjectResult>(result.Result);
        }

        [Fact]
        public async Task TestUpdateClientNotesReturnsForbiddenForNonOwningTrainerAsync()
        {
            var owningTrainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "Jane", Surname = "Smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(owningTrainer, otherTrainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = owningTrainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(otherTrainer.Id);
            var result = await _clientController.UpdateClientNotesAsync(new ClientNotesUpdateDto { ClientId = client.Id, Notes = "not mine" });
            var forbiddenResult = result.Result as ObjectResult;

            Assert.Equal(StatusCodes.Status403Forbidden, forbiddenResult!.StatusCode);
            Assert.Null((await _context.Client.FindAsync(client.Id))!.Notes);
        }

        [Fact]
        public async Task TestChangeClientInformationUpdatesSuccessfullyAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client
            {
                FirstName = "alice",
                Role = UserRole.Client,
                TrainerId = trainer.Id,
                IsActive = true,
                CurrentBlockSession = 1,
                TotalBlockSessions = 8
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var updatedClient = new ClientUpdateDto
            {
                Id = client.Id,
                FirstName = "alice updated",
                IsActive = false,
                CurrentBlockSession = 3,
                TotalBlockSessions = 10
            };

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.ChangeClientInformationAsync(updatedClient);
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.True(response.Success);

            var savedClient = await _context.Client.FindAsync(client.Id);
            Assert.Equal("alice updated", savedClient!.FirstName);
            Assert.False(savedClient.IsActive);
            Assert.Equal(3, savedClient.CurrentBlockSession);
            Assert.Equal(10, savedClient.TotalBlockSessions);
        }

        [Fact]
        public async Task TestChangeClientInformationTriggersBlockTerminationWhenOnLastSessionAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client
            {
                FirstName = "alice",
                Role = UserRole.Client,
                TrainerId = trainer.Id,
                IsActive = true,
                CurrentBlockSession = 7,
                TotalBlockSessions = 8,
                PhoneNumber = "1234567890"
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var updatedClient = new ClientUpdateDto
            {
                Id = client.Id,
                FirstName = "alice",
                IsActive = true,
                CurrentBlockSession = 8,
                TotalBlockSessions = 8
            };

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.ChangeClientInformationAsync(updatedClient);
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.True(response.Success);

            var savedClient = await _context.Client.FindAsync(client.Id);
            Assert.Equal(8, savedClient!.CurrentBlockSession);
            Assert.Equal(8, savedClient.TotalBlockSessions);
        }

        [Fact]
        public async Task TestChangeClientInformationReturnsNotFoundForNonExistentClientAsync()
        {
            var updatedClient = new ClientUpdateDto
            {
                Id = 999,
                FirstName = "NonExistent",
                IsActive = true,
                CurrentBlockSession = 1,
                TotalBlockSessions = 8
            };

            var result = await _clientController.ChangeClientInformationAsync(updatedClient);
            var notFoundResult = result.Result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.False(response.Success);
        }

        [Fact]
        public async Task TestChangeClientInformationReturnsForbiddenForNonOwningTrainerAsync()
        {
            var owningTrainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "Jane", Surname = "Smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(owningTrainer, otherTrainer);
            await _unitOfWork.Complete();

            var client = new Client
            {
                FirstName = "alice",
                Role = UserRole.Client,
                TrainerId = owningTrainer.Id,
                IsActive = true,
                CurrentBlockSession = 1,
                TotalBlockSessions = 8
            };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            var updatedClient = new ClientUpdateDto
            {
                Id = client.Id,
                FirstName = "alice updated",
                IsActive = true,
                CurrentBlockSession = 1,
                TotalBlockSessions = 8
            };

            AuthenticateAsTrainer(otherTrainer.Id);
            var result = await _clientController.ChangeClientInformationAsync(updatedClient);
            var forbiddenResult = result.Result as ObjectResult;
            var response = forbiddenResult!.Value as ApiResponseDto<string>;

            Assert.Equal(StatusCodes.Status403Forbidden, forbiddenResult.StatusCode);
            Assert.NotNull(response);
            Assert.False(response.Success);

            var savedClient = await _context.Client.FindAsync(client.Id);
            Assert.Equal("alice", savedClient!.FirstName);
        }


        [Fact]
        public async Task TestUnAssignTrainerSuccessfullyAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.UnAssignCurrentTrainerAsync(client.Id);
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.True(response.Success);

            var savedClient = await _context.Client.FindAsync(client.Id);
            Assert.Null(savedClient!.TrainerId);
        }

        [Fact]
        public async Task TestUnAssignTrainerReturnsNotFoundForNonExistentClientAsync()
        {
            var result = await _clientController.UnAssignCurrentTrainerAsync(999);
            var notFoundResult = result.Result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.False(response.Success);
        }

        [Fact]
        public async Task TestUnAssignTrainerReturnsForbiddenForNonOwningTrainerAsync()
        {
            var owningTrainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "Jane", Surname = "Smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(owningTrainer, otherTrainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = owningTrainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(otherTrainer.Id);
            var result = await _clientController.UnAssignCurrentTrainerAsync(client.Id);
            var forbiddenResult = result.Result as ObjectResult;
            var response = forbiddenResult!.Value as ApiResponseDto<string>;

            Assert.Equal(StatusCodes.Status403Forbidden, forbiddenResult.StatusCode);
            Assert.NotNull(response);
            Assert.False(response.Success);

            var savedClient = await _context.Client.FindAsync(client.Id);
            Assert.Equal(owningTrainer.Id, savedClient!.TrainerId);
        }

        [Fact]
        public async Task TestAddNewClientByBodySuccessfullyAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var clientDto = new ClientAddDto
            {
                FirstName = "bob",
                TotalBlockSessions = 12
            };

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.AddNewClientAsync(clientDto);
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.True(response.Success);
            Assert.Null(response.Data);
            Assert.Equal("Bob added.", response.Message);

            var savedClient = await _context.Client.FirstOrDefaultAsync(c => c.FirstName == "bob");
            Assert.NotNull(savedClient);
            Assert.Equal(12, savedClient.TotalBlockSessions);
        }

        [Fact]
        public async Task TestAddNewClientAddsTheClientUnderTheCallingTrainerAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "Jane", Surname = "Smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(trainer, otherTrainer);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            await _clientController.AddNewClientAsync(new ClientAddDto { FirstName = "bob", TotalBlockSessions = 12 });

            var savedClient = await _context.Client.SingleAsync(c => c.FirstName == "bob");
            Assert.Equal(trainer.Id, savedClient.TrainerId);
        }


        [Fact]
        public async Task TestRemoveClientByIdSuccessfullyAsync()
        {
            var trainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            await _context.Trainer.AddAsync(trainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = trainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(trainer.Id);
            var result = await _clientController.RemoveClientByIdAsync(client.Id);
            var okResult = result.Result as OkObjectResult;
            var response = okResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.True(response.Success);
            Assert.Null(response.Data);

            var deletedClient = await _context.Client.FindAsync(client.Id);
            Assert.True(deletedClient!.IsDeleted);
        }

        [Fact]
        public async Task TestRemoveClientByIdReturnsNotFoundForNonExistentClientAsync()
        {
            var result = await _clientController.RemoveClientByIdAsync(999);
            var notFoundResult = result.Result as NotFoundObjectResult;
            var response = notFoundResult!.Value as ApiResponseDto<string>;

            Assert.NotNull(response);
            Assert.False(response.Success);
        }

        [Fact]
        public async Task TestRemoveClientByIdReturnsForbiddenForNonOwningTrainerAsync()
        {
            var owningTrainer = new Trainer { FirstName = "John", Surname = "Doe", Role = UserRole.Trainer };
            var otherTrainer = new Trainer { FirstName = "Jane", Surname = "Smith", Role = UserRole.Trainer };
            await _context.Trainer.AddRangeAsync(owningTrainer, otherTrainer);
            await _unitOfWork.Complete();

            var client = new Client { FirstName = "alice", Role = UserRole.Client, TrainerId = owningTrainer.Id, CurrentBlockSession = 1, TotalBlockSessions = 8 };
            await _context.Client.AddAsync(client);
            await _unitOfWork.Complete();

            AuthenticateAsTrainer(otherTrainer.Id);
            var result = await _clientController.RemoveClientByIdAsync(client.Id);
            var forbiddenResult = result.Result as ObjectResult;
            var response = forbiddenResult!.Value as ApiResponseDto<string>;

            Assert.Equal(StatusCodes.Status403Forbidden, forbiddenResult.StatusCode);
            Assert.NotNull(response);
            Assert.False(response.Success);

            var savedClient = await _context.Client.FindAsync(client.Id);
            Assert.False(savedClient!.IsDeleted);
        }
    }
}
