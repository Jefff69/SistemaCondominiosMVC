
using System.Collections.Generic;

namespace SistemaCondominiosMVC.Models
{
    // Contiene los filtros disponibles para consultar los cobros.
    public class FiltroCobrosViewModel
    {
        public int? IdPersona { get; set; }

        public int? Mes { get; set; }

        public int? Anno { get; set; }

        public string Estado { get; set; }

        // Listas para llenar los desplegables.
        public List<PersonaSeleccionableViewModel> Clientes { get; set; }
            = new List<PersonaSeleccionableViewModel>();

        public List<int> AnnosDisponibles { get; set; }
            = new List<int>();

        public List<KeyValuePair<int, string>> MesesDisponibles { get; set; }
            = new List<KeyValuePair<int, string>>();
    }
}
