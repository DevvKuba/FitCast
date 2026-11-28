using AutoMapper;
using ClientDashboard_API.Dto_s;
using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;
using ClientDashboard_API.Interfaces.Repositories;
using ClientDashboard_API.Interfaces.Helpers;
using Microsoft.EntityFrameworkCore;


namespace ClientDashboard_API.Data
{
    public class ClientRepository(DataContext context, IPasswordHasher passwordHasher, IMapper mapper) : IClientRepository
    {
        public async Task<List<ClientResponseDto>> GetTrainerClientDtosAsync(int trainerId)
        {
            return await context.Client.Where(x => x.TrainerId == trainerId)
                .OrderByDescending(x => x.IsActive)
                .Select(c => new ClientResponseDto
                {
                    Id = c.Id,
                    FirstName = c.FirstName,
                    Surname = c.Surname,
                    IsActive = c.IsActive,
                    CurrentBlockSession = c.CurrentBlockSession,
                    TotalBlockSessions = c.TotalBlockSessions,
                    CreatedAt = c.CreatedAt,
                    Notes = c.Notes
                })
                .ToListAsync();
        }

        public async Task<List<Client>> GetAllTrainerClientsIncludingSoftDeleteAsync(int trainerId)
        {
            var clients = await context.Client.Where(x => x.TrainerId == trainerId)
               .OrderByDescending(x => x.IsActive)
               .IgnoreQueryFilters()
               .ToListAsync();
            return clients;
        }

        public void UpdateAddingClientCurrentSessionAsync(Client client)
        {
            int newCurrentSession = client.CurrentBlockSession + 1;
            if (newCurrentSession > client.TotalBlockSessions)
            {
                newCurrentSession = 1;
            }

            client.CurrentBlockSession = newCurrentSession;
        }

        public void UpdateClientDetailsUponRegisterationAsync(Trainer trainer, Client client, RegisterDto clientDetails)
        {
            client.Surname = clientDetails.Surname;
            client.Email = clientDetails.Email;
            client.PhoneNumber = clientDetails.PhoneNumber.Replace(" ", "");
            client.PasswordHash = passwordHasher.Hash(clientDetails.Password);
        }

        public void UpdateDeletingClientCurrentSession(Client client)
        {
            int newCurrentSession = client.CurrentBlockSession - 1;

            if (newCurrentSession == 0)
            {
                if (client.TotalBlockSessions is not null)
                {
                    newCurrentSession = (int)client.TotalBlockSessions;
                }

            }

            client.CurrentBlockSession = newCurrentSession;
        }

        public bool UpdateClientNotes(Client client, string? notes)
        {
            var cleanedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (cleanedNotes == client.Notes)
            {
                return false;
            }

            client.Notes = cleanedNotes;
            return true;
        }

        public void UpdateClientDetailsAsync(Client client, ClientUpdateDto updatedClient)
        {
            if(updatedClient.FirstName != null) updatedClient.FirstName = updatedClient.FirstName.ToLower();

            mapper.Map(updatedClient, client);
        }

        public async Task<Client?> GetClientByNameWithTrainerAsync(Trainer trainer, string clientName)
        {
            var client = await context.Client
                .Where(c => c.FirstName == clientName.ToLower() &&
                c.TrainerId == trainer.Id)
                .Include(c => c.Trainer)
                .FirstOrDefaultAsync();
            return client;
        }

        public async Task<Client?> GetClientByIdAsync(int? id)
        {
            var clientData = await context.Client.Where(x => x.Id == id).FirstOrDefaultAsync();
            return clientData;
        }

        public async Task<Client?> GetClientByIdWithWorkoutsAsync(int id)
        {
            var client = await context.Client.Where(c => c.Id == id).Include(x => x.Workouts).FirstOrDefaultAsync();
            return client;

        }
        public async Task<Client?> GetClientByIdWithTrainerAsync(int id)
        {
            var client = await context.Client.Where(c => c.Id == id).Include(x => x.Trainer).FirstOrDefaultAsync();
            return client;
        }

        public async Task<Client?> GetClientByEmailAsync(string email)
        {
           var client = await context.Client.Where(c => c.Email == email).FirstOrDefaultAsync();
            return client;
        }


        public void UnassignTrainerAsync(Client client)
        {
            client.TrainerId = null;
        }

        // TODO eventually when pipeline is no longer needed, maybe trainerId a non-nullable type
        public async Task<Client?> AddNewClientUnderTrainerAsync(string clientName, int? blockSessions, int? trainerId)
        {
            var trainer = await context.Trainer.Where(x => x.Id == trainerId).FirstOrDefaultAsync();
            var newClient = new Client
            {
                FirstName = clientName.ToLower(),
                Role = Enums.UserRole.Client,
                IsActive = true,
                CurrentBlockSession = 0,
                TotalBlockSessions = blockSessions,
                TrainerId = trainerId,
                Trainer = trainer,
            };

            await context.Client.AddAsync(newClient);

            return newClient;
        }

        public async Task<List<Client>> GetSoftDeletedClientsOlderThanAsync(DateTime cutoffDate)
        {
            var clients = await context.Client
                .Where(c => c.IsDeleted && c.DeletedAt.HasValue && c.DeletedAt.Value <= cutoffDate)
                 .IgnoreQueryFilters()
                .ToListAsync();
            return clients;
        }

        public void SoftDeleteClientAsync(Client client)
        {
            client.IsDeleted = true;
            client.DeletedAt = DateTime.UtcNow;
        }

        public void RemoveClient(Client client)
        {
            context.Client.Remove(client);
        }

        public void RemoveClients(List<Client> clients)
        {
            foreach (var c in clients)
            {
                context.Client.Remove(c);
            }
        }
    }
}
