using AutoMapper;
using FitCast.Api.Dto_s;
using FitCast.Api.DTOs;
using FitCast.Api.Entities;
using FitCast.Api.Entities.ML.NET_Training_Entities;

namespace FitCast.Api.Helpers
{
    public class AutoMapperProfiles : Profile
    {
        public AutoMapperProfiles()
        {
            CreateMap<Workout, WorkoutDto>();
            CreateMap<Client, WorkoutDto>();
            CreateMap<ClientUpdateDto, Client>();
            CreateMap<WorkoutUpdateDto, Workout>();
            CreateMap<TrainerUpdateDto, Trainer>();
            CreateMap<PaymentUpdateDto, Payment>();
            CreateMap<TrainerDailyRevenueDto, TrainerDailyRevenue>();
            CreateMap<Notification, NotificationResponseDto>();
            CreateMap<BookingSeriesCreateDto, BookingSeries>();
            CreateMap<BookingSeries, BookingSeriesCreateDto>();
            CreateMap<BookingSeriesUpdateDto, BookingSeries>();
            CreateMap<BookedSessionSlotDto, BookedSessionSlot>();
            CreateMap<MaterializedBookedSessionSlotDto, BookedSessionSlot>();
        }
    }
}
