
namespace SistemaCondominiosMVC.Models
{
    public class Servicio
    {
        // Identificador único del servicio.
        public int IdServicio { get; set; }

        // Nombre y descripción del servicio.
        public string Nombre { get; set; }
        public string Descripcion { get; set; }

        // Precio establecido para el servicio.
        public decimal Precio { get; set; }

        // Categoría a la que pertenece el servicio.
        public int IdCategoria { get; set; }

        // Nombre de la categoría a la que pertenece el servicio.
        public string NombreCategoria { get; set; }

        // Indica si el servicio está activo o inactivo.
        public bool Estado { get; set; }

        // Indica si el servicio tiene cobros pendientes asociados.
        public bool TieneCobrosPendientes { get; set; }
    }
}
