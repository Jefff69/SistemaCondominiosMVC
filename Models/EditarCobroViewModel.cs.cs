
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SistemaCondominiosMVC.Models
{
    public class EditarCobroViewModel
    {
        public int IdCobro { get; set; }

        public int IdCasa { get; set; }

        public string NombreCasa { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un mes.")]
        public int? Mes { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un año.")]
        public int? Anno { get; set; }

        public decimal Monto { get; set; }

        public string Estado { get; set; }

        public List<int> ServiciosSeleccionados { get; set; }
            = new List<int>();

        public List<ServicioSeleccionableViewModel> Servicios { get; set; }
            = new List<ServicioSeleccionableViewModel>();

        public List<int> AnnosDisponibles { get; set; }
            = new List<int>();

        public List<KeyValuePair<int, string>> MesesDisponibles { get; set; }
            = new List<KeyValuePair<int, string>>();
    }
}
