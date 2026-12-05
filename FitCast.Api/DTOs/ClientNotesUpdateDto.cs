using FitCast.Api.Entities;
using System.ComponentModel.DataAnnotations;

namespace FitCast.Api.DTOs
{
    public class ClientNotesUpdateDto
    {
        public required int ClientId { get; set; }

        [MaxLength(Client.NotesMaxLength, ErrorMessage = "Notes can be at most 2000 characters.")]
        public string? Notes { get; set; }
    }
}
