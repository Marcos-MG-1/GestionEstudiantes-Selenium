using Microsoft.AspNetCore.Identity;

namespace GestionEstudiantes.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string Nombre { get; set; } = "";
    }
}