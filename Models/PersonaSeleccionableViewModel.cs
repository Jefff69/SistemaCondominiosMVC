
namespace SistemaCondominiosMVC.Models
{
    // Representa una persona que puede seleccionarse
    // en el formulario de creación de cobros.
    public class PersonaSeleccionableViewModel
    {
        // Identificador de la persona en la base de datos.
        public int IdPersona { get; set; }

        // Nombre de la persona.
        public string Nombre { get; set; }

        // Apellido de la persona.
        public string Apellido { get; set; }

        // Correo electrónico de la persona.
        public string Email { get; set; }

        // Nombre completo para mostrar en la lista desplegable.
        public string NombreCompleto
        {
            get { return Nombre + " " + Apellido; }
        }
    }
}
