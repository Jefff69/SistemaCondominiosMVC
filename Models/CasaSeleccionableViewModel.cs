
namespace SistemaCondominiosMVC.Models
{
    // Representa una casa disponible en el formulario de cobros.
    public class CasaSeleccionableViewModel
    {
        // Identificador de la casa en la base de datos.
        public int IdCasa { get; set; }

        // Nombre que se mostrará en la lista desplegable.
        public string NombreCasa { get; set; }

        // Persona propietaria de la casa.
        public int IdPersona { get; set; }

        // Cantidad de metros cuadrados de la casa.
        public int MetrosCuadrados { get; set; }

        // Precio registrado para la casa.
        public decimal Precio { get; set; }
    }
}
