using FitCast.Api.DTOs;
using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface ILoginService
    {
        Task<ApiResponseDto<UserDto>> Handle(LoginDto loginDto);
    }
}
