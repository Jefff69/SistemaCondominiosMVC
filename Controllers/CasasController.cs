using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data;
using SistemaCondominiosMVC.Data;
using SistemaCondominiosMVC.Models;
using SistemaCondominiosMVC.Filtros;
using System.Web.Mvc;
using System.Data.SqlClient;

namespace SistemaCondominiosMVC.Controllers
{
    // Todas las acciones de este controlador requieren una sesión activa.
    [Empleado]
    public class CasasController : Controller
    {
        // GET: Casas
            public ActionResult Index()
        {
            DataTable tabla = AccesoDatos.EjecutarConsulta("SP_ConsultarCasas");

            List<Casa> casas = new List<Casa>();

            foreach (DataRow fila in tabla.Rows)
            {
                Casa casa = new Casa();

                casa.IdCasa = Convert.ToInt32(fila["id_casa"]);
                casa.NombreCasa = fila["nombre_casa"].ToString();
                casa.MetrosCuadrados = Convert.ToDecimal(fila["metros_cuadrados"]);
                casa.NumeroHabitaciones = Convert.ToInt32(fila["numero_habitaciones"]);
                casa.NumeroBanos = Convert.ToInt32(fila["numero_banos"]);
                casa.Precio = Convert.ToDecimal(fila["precio"]);
                casa.FechaConstruccion = Convert.ToDateTime(fila["fecha_construccion"]);
                casa.Estado = Convert.ToBoolean(fila["estado"]);
                casa.NombrePropietario = fila["nombre"].ToString();
                casa.ApellidoPropietario = fila["apellido"].ToString();
                casa.EmailPropietario = fila["email"].ToString();

                casas.Add(casa);
            }

            return View(casas);
        }







        // Carga los propietarios activos para el formulario de casas.
        private List<SelectListItem> ObtenerPropietarios()
        {
            DataTable tabla = AccesoDatos.EjecutarConsulta("SP_ConsultarPersonasActivas");

            List<SelectListItem> propietarios = new List<SelectListItem>();

            foreach (DataRow fila in tabla.Rows)
            {
                propietarios.Add(new SelectListItem
                {
                    Value = fila["id_persona"].ToString(),
                    Text = fila["nombre"].ToString() + " " + fila["apellido"].ToString()
                });
            }

            return propietarios;
        }





        // GET: Casas/Crear
        [HttpGet]
        public ActionResult Crear()
        {
            Casa casa = new Casa();

            ViewBag.Propietarios = ObtenerPropietarios();

            return View(casa);
        }






        // POST: Casas/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Crear(Casa casa)
        {
            // Validaciones básicas del formulario.
            if (string.IsNullOrWhiteSpace(casa.NombreCasa))
            {
                ModelState.AddModelError("NombreCasa", "El nombre de la casa es obligatorio.");
            }

            if (casa.NombreCasa != null && casa.NombreCasa.Length > 50)
            {
                ModelState.AddModelError("NombreCasa", "El nombre no puede superar los 50 caracteres.");
            }

            if (casa.MetrosCuadrados <= 0 || casa.MetrosCuadrados % 1 != 0)
            {
                ModelState.AddModelError("MetrosCuadrados", "Los metros cuadrados deben ser un número entero mayor que cero.");
            }

            if (casa.NumeroHabitaciones < 1 || casa.NumeroHabitaciones > 8)
            {
                ModelState.AddModelError("NumeroHabitaciones", "Las habitaciones deben estar entre 1 y 8.");
            }

            if (casa.NumeroBanos < 1 || casa.NumeroBanos > 4)
            {
                ModelState.AddModelError("NumeroBanos", "Los baños deben estar entre 1 y 4.");
            }

            if (casa.IdPersona <= 0)
            {
                ModelState.AddModelError("IdPersona", "Debe seleccionar un propietario.");
            }

            if (casa.FechaConstruccion == DateTime.MinValue)
            {
                ModelState.AddModelError("FechaConstruccion", "Debe indicar la fecha de construcción.");
            }

            // Si hay errores, vuelve a mostrar el formulario.
            if (!ModelState.IsValid)
            {
                ViewBag.Propietarios = ObtenerPropietarios();
                return View(casa);
            }

            try
            {
                SqlParameter[] parametros =
                {
            new SqlParameter("@nombre_casa", casa.NombreCasa),
            new SqlParameter("@metros_cuadrados", Convert.ToInt32(casa.MetrosCuadrados)),
            new SqlParameter("@numero_habitaciones", casa.NumeroHabitaciones),
            new SqlParameter("@numero_banos", casa.NumeroBanos),
            new SqlParameter("@id_persona", casa.IdPersona),
            new SqlParameter("@fecha_construccion", casa.FechaConstruccion)
        };

                AccesoDatos.EjecutarComando("SP_RegistrarCasa", parametros);

                TempData["Mensaje"] = "La casa se registró correctamente.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);

                ViewBag.Propietarios = ObtenerPropietarios();

                return View(casa);
            }
        }





        // GET: Casas/Editar/5
        [HttpGet]
        public ActionResult Editar(int id)
        {
            // Consultar la casa por su identificador.
            SqlParameter[] parametros =
            {
        new SqlParameter("@id_casa", id)
    };

            DataTable tabla = AccesoDatos.EjecutarConsultaConParametros(
                "SP_ConsultarCasaPorId", parametros);

            // Comprobar que la casa exista.
            if (tabla.Rows.Count == 0)
            {
                TempData["MensajeError"] = "La casa solicitada no existe.";
                return RedirectToAction("Index");
            }

            DataRow fila = tabla.Rows[0];

            // Comprobar si la casa está activa.
            bool estado = Convert.ToBoolean(fila["estado"]);

            if (!estado)
            {
                TempData["MensajeError"] = "No se puede modificar una casa inactiva.";
                return RedirectToAction("Index");
            }

            // Comprobar las restricciones de servicios y cobros.
            bool tieneServiciosActivos =
                Convert.ToBoolean(fila["TieneServiciosActivos"]);

            bool tieneCobrosPendientes =
                Convert.ToBoolean(fila["TieneCobrosPendientes"]);

            if (tieneServiciosActivos && tieneCobrosPendientes)
            {
                TempData["MensajeError"] =
                    "No se puede modificar la casa porque tiene servicios activos y cobros pendientes.";

                return RedirectToAction("Index");
            }

            // Cargar los datos de la casa.
            Casa casa = new Casa();

            casa.IdCasa = Convert.ToInt32(fila["id_casa"]);
            casa.NombreCasa = fila["nombre_casa"].ToString();
            casa.MetrosCuadrados = Convert.ToDecimal(fila["metros_cuadrados"]);
            casa.NumeroHabitaciones = Convert.ToInt32(fila["numero_habitaciones"]);
            casa.NumeroBanos = Convert.ToInt32(fila["numero_banos"]);
            casa.Precio = Convert.ToDecimal(fila["precio"]);
            casa.IdPersona = Convert.ToInt32(fila["id_persona"]);
            casa.FechaConstruccion = Convert.ToDateTime(fila["fecha_construccion"]);
            casa.Estado = estado;

            // Cargar propietarios para el desplegable.
            ViewBag.Propietarios = ObtenerPropietarios();

            return View(casa);
        }




        // POST: Casas/Editar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(Casa casa)
        {
            // Validar el nombre.
            if (string.IsNullOrWhiteSpace(casa.NombreCasa))
            {
                ModelState.AddModelError("NombreCasa", "El nombre de la casa es obligatorio.");
            }

            if (casa.NombreCasa != null && casa.NombreCasa.Length > 50)
            {
                ModelState.AddModelError("NombreCasa", "El nombre no puede superar los 50 caracteres.");
            }

            // Validar los metros cuadrados.
            if (casa.MetrosCuadrados <= 0 || casa.MetrosCuadrados % 1 != 0)
            {
                ModelState.AddModelError("MetrosCuadrados", "Los metros cuadrados deben ser mayores a cero y enteros.");
            }

            // Validar habitaciones y baños.
            if (casa.NumeroHabitaciones < 1 || casa.NumeroHabitaciones > 8)
            {
                ModelState.AddModelError("NumeroHabitaciones", "Las habitaciones deben estar entre 1 y 8.");
            }

            if (casa.NumeroBanos < 1 || casa.NumeroBanos > 4)
            {
                ModelState.AddModelError("NumeroBanos", "Los baños deben estar entre 1 y 4.");
            }

            if (casa.IdPersona <= 0)
            {
                ModelState.AddModelError("IdPersona", "Debe seleccionar un propietario.");
            }

            if (casa.FechaConstruccion == DateTime.MinValue)
            {
                ModelState.AddModelError("FechaConstruccion", "Debe indicar la fecha de construcción.");
            }

            // Si existen errores, volver a mostrar el formulario.
            if (!ModelState.IsValid)
            {
                ViewBag.Propietarios = ObtenerPropietarios();
                return View(casa);
            }

            try
            {
                SqlParameter[] parametros =
                {
            new SqlParameter("@id_casa", casa.IdCasa),
            new SqlParameter("@nombre_casa", casa.NombreCasa),
            new SqlParameter("@metros_cuadrados", Convert.ToInt32(casa.MetrosCuadrados)),
            new SqlParameter("@numero_habitaciones", casa.NumeroHabitaciones),
            new SqlParameter("@numero_banos", casa.NumeroBanos),
            new SqlParameter("@id_persona", casa.IdPersona),
            new SqlParameter("@fecha_construccion", casa.FechaConstruccion)
        };

                AccesoDatos.EjecutarComando("SP_ActualizarCasa", parametros);

                TempData["Mensaje"] = "La casa se modificó correctamente.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);

                ViewBag.Propietarios = ObtenerPropietarios();

                return View(casa);
            }
        }






        // POST: Casas/Inactivar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Inactivar(int id)
        {
            try
            {
                SqlParameter[] parametros =
                {
            new SqlParameter("@id_casa", id)
        };

                AccesoDatos.EjecutarComando("SP_InactivarCasa", parametros);

                TempData["Mensaje"] = "La casa se inactivó correctamente.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["MensajeError"] = ex.Message;

                return RedirectToAction("Index");
            }
        }






    }
}