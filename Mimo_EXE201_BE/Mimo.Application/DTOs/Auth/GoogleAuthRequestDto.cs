using System.ComponentModel.DataAnnotations;

namespace Mimo.Application.DTOs.Auth
{
    public class GoogleAuthRequestDto
    {
        [Required(ErrorMessage = "Google ID Token là bắt buộc")]
        public string IdToken { get; set; } = string.Empty;
    }
}
