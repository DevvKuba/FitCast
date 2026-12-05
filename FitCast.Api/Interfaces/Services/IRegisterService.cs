using FitCast.Api.DTOs;
using FitCast.Api.Entities;

namespace FitCast.Api.Interfaces.Services
{
    public interface IRegisterService
    {
        Task<ApiResponseDto<string>> Handle(RegisterDto registerDto);
    }
}
