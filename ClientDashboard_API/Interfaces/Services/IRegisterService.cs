using ClientDashboard_API.DTOs;
using ClientDashboard_API.Entities;

namespace ClientDashboard_API.Interfaces.Services
{
    public interface IRegisterService
    {
        Task<ApiResponseDto<string>> Handle(RegisterDto registerDto);
    }
}
