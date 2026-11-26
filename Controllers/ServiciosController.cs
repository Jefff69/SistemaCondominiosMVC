
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using SistemaCondominiosMVC.Data;
using SistemaCondominiosMVC.Models;
using SistemaCondominiosMVC.Filtros;

namespace SistemaCondominiosMVC.Controllers
{
    public class ServiciosController : Controller
    {
        // Carga todas las categorías disponibles para el formulario.
        private void CargarCategorias()
        {
            DataTable tabla = AccesoDatos.EjecutarConsulta("SP_ConsultarCategorias");

            List<SelectListItem> categorias = new List<SelectListItem>();

            foreach (DataRow fila in tabla.Rows)
            {
                categorias.Add(new SelectListItem
                {
                    Value = fila["id_categoria"].ToString(),
                    Text = fila["nombre"].ToString()
                });
            }

            ViewBag.Categorias = new SelectList(categorias, "Value", "Text");
        }






        // Busca un servicio por su identificador.
        private Servicio ObtenerServicio(int id)
        {
            DataTable tabla = AccesoDatos.EjecutarConsultaConId(
                "SP_ConsultarServicioPorId",
                "@id_servicio",
                id
            );

            if (tabla.Rows.Count == 0)
                return null;

            DataRow fila = tabla.Rows[0];

            // Convierte los datos de SQL al modelo Servicio.
            Servicio servicio = new Servicio
            {
                IdServicio = Convert.ToInt32(fila["id_servicio"]),
                Nombre = fila["nombre"].ToString(),
                Descripcion = fila["descripcion"].ToString(),
                Precio = Convert.ToDecimal(fila["precio"]),
                IdCategoria = Convert.ToInt32(fila["id_categoria"]),
                Estado = Convert.ToBoolean(fila["estado"]),
                TieneCobrosPendientes = Convert.ToBoolean(fila["TieneCobrosPendientes"])
            };

            return servicio;
        }





        // Muestra el listado de servicios.
        [Empleado]
        public ActionResult Index()
        {
            DataTable tabla = AccesoDatos.EjecutarConsulta("SP_ConsultarServicios");

            List<Servicio> servicios = new List<Servicio>();

            foreach (DataRow fila in tabla.Rows)
            {
                Servicio servicio = new Servicio();

                servicio.IdServicio = Convert.ToInt32(fila["id_servicio"]);
                servicio.Nombre = fila["nombre"].ToString();
                servicio.Descripcion = fila["descripcion"].ToString();
                servicio.Precio = Convert.ToDecimal(fila["precio"]);
                servicio.IdCategoria = Convert.ToInt32(fila["id_categoria"]);
                servicio.NombreCategoria = fila["nombre_categoria"].ToString();
                servicio.Estado = Convert.ToBoolean(fila["estado"]);

                servicios.Add(servicio);
            }

            return View(servicios);
        }

        // Muestra el formulario para registrar un servicio.
        [Empleado]
        public ActionResult Crear()
        {
            CargarCategorias();

            return View();
        }

        // Valida y registra el nuevo servicio.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Empleado]
        public ActionResult Crear(Servicio servicio)
        {
            if (string.IsNullOrWhiteSpace(servicio.Nombre))
                ModelState.AddModelError("Nombre", "El nombre es obligatorio.");

            if (string.IsNullOrWhiteSpace(servicio.Descripcion))
                ModelState.AddModelError("Descripcion", "La descripción es obligatoria.");

            if (servicio.Nombre != null && servicio.Nombre.Length > 250)
                ModelState.AddModelError("Nombre", "Máximo 250 caracteres.");

            if (servicio.Descripcion != null && servicio.Descripcion.Length > 250)
                ModelState.AddModelError("Descripcion", "Máximo 250 caracteres.");

            if (servicio.Precio <= 0)
                ModelState.AddModelError("Precio", "El precio debe ser mayor que cero.");

            if (servicio.IdCategoria <= 0)
                ModelState.AddModelError("IdCategoria", "Seleccione una categoría.");

            if (!ModelState.IsValid)
            {
                CargarCategorias();
                return View(servicio);
            }

            // Envía los datos al procedimiento almacenado.
            SqlParameter[] parametros =
            {
                new SqlParameter("@nombre", servicio.Nombre.Trim()),
                new SqlParameter("@descripcion", servicio.Descripcion.Trim()),
                new SqlParameter("@precio", servicio.Precio),
                new SqlParameter("@id_categoria", servicio.IdCategoria)
            };

            try
            {
                AccesoDatos.EjecutarComando("SP_InsertarServicio", parametros);

                ViewBag.Titulo = "Servicio registrado";
                ViewBag.Mensaje = "El servicio se registró correctamente.";
                ViewBag.Tipo = "Success";

                return View("Mensaje");
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "No fue posible registrar el servicio. Verifique los datos.");
                CargarCategorias();

                return View(servicio);
            }
        }




        // Muestra el formulario para editar un servicio.
        [Empleado]
        public ActionResult Editar(int id)
        {
            Servicio servicio = ObtenerServicio(id);

            // Verifica que el servicio exista.
            if (servicio == null)
            {
                TempData["MensajeError"] = "El servicio no existe.";
                return RedirectToAction("Index");
            }

            // Impide modificar servicios inactivos.
            if (!servicio.Estado)
            {
                ViewBag.Titulo = "Servicio no disponible";
                ViewBag.Mensaje = "No se puede modificar un servicio inactivo.";
                ViewBag.Tipo = "Error";

                return View("Mensaje");
            }

            // Impide modificar servicios asociados a cobros pendientes.
            if (servicio.TieneCobrosPendientes)
            {
                ViewBag.Titulo = "Modificación bloqueada";
                ViewBag.Mensaje = "No se puede modificar un servicio asociado a cobros pendientes.";
                ViewBag.Tipo = "Error";

                return View("Mensaje");
            }

            // Carga las categorías disponibles para el formulario.
            CargarCategorias();

            return View(servicio);
        }




        // Valida y guarda las modificaciones de un servicio.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Empleado]
        public ActionResult Editar(Servicio servicio)
        {
            // Valida los campos permitidos para la modificación.
            if (string.IsNullOrWhiteSpace(servicio.Descripcion))
                ModelState.AddModelError("Descripcion", "La descripción es obligatoria.");

            if (servicio.Descripcion != null && servicio.Descripcion.Length > 250)
                ModelState.AddModelError("Descripcion", "Máximo 250 caracteres.");

            if (servicio.Precio <= 0)
                ModelState.AddModelError("Precio", "El precio debe ser mayor que cero.");

            if (servicio.IdCategoria <= 0)
                ModelState.AddModelError("IdCategoria", "Seleccione una categoría.");

            // Si hay errores, devuelve el formulario con las categorías.
            if (!ModelState.IsValid)
            {
                Servicio original = ObtenerServicio(servicio.IdServicio);

                if (original != null)
                    servicio.Nombre = original.Nombre;

                CargarCategorias();

                return View(servicio);
            }

            // Envía los datos de modificación al procedimiento almacenado.
            SqlParameter[] parametros =
            {
        new SqlParameter("@id_servicio", servicio.IdServicio),
        new SqlParameter("@descripcion", servicio.Descripcion.Trim()),
        new SqlParameter("@precio", servicio.Precio),
        new SqlParameter("@id_categoria", servicio.IdCategoria)
    };

            try
            {
                AccesoDatos.EjecutarComando("SP_ActualizarServicio", parametros);

                ViewBag.Titulo = "Servicio actualizado";
                ViewBag.Mensaje = "El servicio se actualizó correctamente.";
                ViewBag.Tipo = "Success";

                return View("Mensaje");
            }
            catch (Exception)
            {
                // Mantiene los datos del formulario ante un error.
                Servicio original = ObtenerServicio(servicio.IdServicio);

                if (original != null)
                    servicio.Nombre = original.Nombre;

                ModelState.AddModelError("", "No fue posible modificar el servicio. Verifique los datos.");

                CargarCategorias();

                return View(servicio);
            }
        }





        // Inactiva un servicio si cumple las condiciones establecidas.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Empleado]
        public ActionResult Inactivar(int id)
        {
            // Busca el servicio antes de intentar inactivarlo.
            Servicio servicio = ObtenerServicio(id);

            if (servicio == null)
            {
                TempData["MensajeError"] = "El servicio no existe.";
                return RedirectToAction("Index");
            }

            // Verifica que el servicio esté activo.
            if (!servicio.Estado)
            {
                TempData["MensajeError"] = "El servicio ya se encuentra inactivo.";
                return RedirectToAction("Index");
            }

            // Bloquea la operación si existen cobros pendientes.
            if (servicio.TieneCobrosPendientes)
            {
                TempData["MensajeError"] = "El servicio tiene cobros pendientes y no puede inactivarse.";
                return RedirectToAction("Index");
            }

            // Envía el identificador al procedimiento almacenado.
            SqlParameter[] parametros =
            {
        new SqlParameter("@id_servicio", id)
    };

            try
            {
                AccesoDatos.EjecutarComando("SP_InactivarServicio", parametros);

                ViewBag.Titulo = "Servicio inactivado";
                ViewBag.Mensaje = "El servicio se inactivó correctamente.";
                ViewBag.Tipo = "Success";

                return View("Mensaje");
            }
            catch (Exception)
            {
                TempData["MensajeError"] = "No fue posible inactivar el servicio.";
                return RedirectToAction("Index");
            }
        }







    }
}
