using ClientDashboard_API.Entities;

namespace ClientDashboard_API.Interfaces.Services
{
    public interface IMessageService
    {
        void PipelineClientBlockCompletionReminder(string clientName);

        void InitialiseBaseTwillioClient();

        void SendSMSMessage(Trainer trainer, string senderPhoneNumber, string notificationMessage);
    }
}
