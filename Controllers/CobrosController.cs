
using System;
using System.Collections.Generic;
using System.Data;
using System.Web.Mvc;
using SistemaCondominiosMVC.Data;
using SistemaCondominiosMVC.Models;
using SistemaCondominiosMVC.Filtros;
using System.Data.SqlClient;
using System.Linq;
using System.Xml.Linq;

namespace SistemaCondominiosMVC.Controllers
{
    // Todas las acciones de cobros requieren una sesión activa.
    [SesionActiva]
    // Controlador encargado de consultar los cobros.
    public class CobrosController : Controller
    {



        // Obtiene los cobros y los envía a la vista.
        public ActionResult Index(
            int? idPersona,
            int? mes,
            int? anno,
            string estado)
        {
            // Identificamos al usuario que inició sesión.
            int idUsuario = Convert.ToInt32(Session["IdPersona"]);

            bool esEmpleado =
                Session["EsEmpleado"] is bool empleado && empleado;

            // Los clientes solamente pueden consultar sus propios cobros.
            if (!esEmpleado)
            {
                idPersona = idUsuario;

                // Los filtros son exclusivos de los empleados.
                mes = null;
                anno = null;
                estado = null;
            }

            // Preparamos el modelo de filtros.
            FiltroCobrosViewModel filtros = new FiltroCobrosViewModel();

            filtros.IdPersona = idPersona;
            filtros.Mes = mes;
            filtros.Anno = anno;
            filtros.Estado = estado;

            // Cargamos los clientes activos para los empleados.
            if (esEmpleado)
            {
                DataTable tablaClientes =
                    AccesoDatos.EjecutarConsulta(
                        "SP_ConsultarPersonasActivas");

                foreach (DataRow fila in tablaClientes.Rows)
                {
                    filtros.Clientes.Add(new PersonaSeleccionableViewModel
                    {
                        IdPersona = Convert.ToInt32(fila["id_persona"]),
                        Nombre = fila["nombre"].ToString(),
                        Apellido = fila["apellido"].ToString(),
                        Email = fila["email"].ToString()
                    });
                }
            }

            // Cargamos los años disponibles.
            for (int anio = 2024; anio <= 2034; anio++)
            {
                filtros.AnnosDisponibles.Add(anio);
            }

            // Cargamos los meses.
            string[] nombresMeses =
            {
        "Enero", "Febrero", "Marzo", "Abril",
        "Mayo", "Junio", "Julio", "Agosto",
        "Septiembre", "Octubre", "Noviembre", "Diciembre"
    };

            for (int i = 0; i < nombresMeses.Length; i++)
            {
                filtros.MesesDisponibles.Add(
                    new KeyValuePair<int, string>(
                        i + 1,
                        nombresMeses[i]));
            }

            // Preparamos los parámetros del procedimiento almacenado.
            SqlParameter[] parametros =
            {
        new SqlParameter("@id_persona", SqlDbType.Int)
        {
            Value = (object)idPersona ?? DBNull.Value
        },

        new SqlParameter("@mes", SqlDbType.Int)
        {
            Value = (object)mes ?? DBNull.Value
        },

        new SqlParameter("@anno", SqlDbType.Int)
        {
            Value = (object)anno ?? DBNull.Value
        },

        new SqlParameter("@estado", SqlDbType.NVarChar, 50)
        {
            Value = string.IsNullOrWhiteSpace(estado)
                ? (object)DBNull.Value
                : estado
        }
    };

            // Consultamos los cobros.
            DataTable tabla =
                AccesoDatos.EjecutarConsultaConParametros(
                    "SP_ConsultarCobros",
                    parametros);

            // Convertimos los resultados en objetos Cobro.
            List<Cobro> cobros = new List<Cobro>();

            foreach (DataRow fila in tabla.Rows)
            {
                Cobro cobro = new Cobro();

                cobro.IdCobro = Convert.ToInt32(fila["id_cobro"]);
                cobro.IdCasa = Convert.ToInt32(fila["id_casa"]);
                cobro.Mes = Convert.ToInt32(fila["mes"]);
                cobro.Anno = Convert.ToInt32(fila["anno"]);
                cobro.Estado = fila["estado"].ToString();
                cobro.Monto = Convert.ToDecimal(fila["monto"]);

                cobro.FechaPagada =
                    fila["fecha_pagada"] == DBNull.Value
                    ? (DateTime?)null
                    : Convert.ToDateTime(fila["fecha_pagada"]);

                cobro.NombreCasa = fila["nombre_casa"].ToString();
                cobro.NombrePropietario = fila["nombre"].ToString();
                cobro.ApellidoPropietario = fila["apellido"].ToString();

                cobros.Add(cobro);
            }

            // Enviamos los cobros y los filtros a la vista.
            ViewBag.EsEmpleado = esEmpleado;

            return View(
                new Tuple<IEnumerable<Cobro>, FiltroCobrosViewModel>(
                    cobros,
                    filtros
                )
            );
        }







        // Muestra el formulario para modificar un cobro existente.
        [HttpGet]
        [Empleado]
        public ActionResult Editar(int id)
        {
            try
            {
                // Consultar los datos generales del cobro.
                SqlParameter[] parametrosCobro =
                {
                    new SqlParameter("@id_cobro", SqlDbType.Int)
                    {
                        Value = id
                    }
                };

                DataTable tablaCobro =
                    AccesoDatos.EjecutarConsultaConParametros(
                        "SP_ConsultarCobroPorId",
                        parametrosCobro
                    );

                // Verificar que el cobro exista.
                if (tablaCobro.Rows.Count == 0)
                {
                    TempData["Error"] = "El cobro solicitado no existe.";
                    return RedirectToAction("Index");
                }

                DataRow filaCobro = tablaCobro.Rows[0];

                // Solo se pueden modificar cobros pendientes.
                if (filaCobro["estado"].ToString() != "Pendiente")
                {
                    TempData["Error"] =
                        "Solamente se pueden modificar cobros pendientes.";

                    return RedirectToAction("Index");
                }

                int mes = Convert.ToInt32(filaCobro["mes"]);
                int anno = Convert.ToInt32(filaCobro["anno"]);

                // El periodo debe ser posterior al mes actual.
                DateTime periodoCobro = new DateTime(anno, mes, 1);
                DateTime periodoActual =
                    new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

                if (periodoCobro <= periodoActual)
                {
                    TempData["Error"] =
                        "No se pueden modificar cobros del mes actual o anteriores.";

                    return RedirectToAction("Index");
                }

                // Crear el modelo con los datos del cobro.
                EditarCobroViewModel modelo = new EditarCobroViewModel
                {
                    IdCobro = Convert.ToInt32(filaCobro["id_cobro"]),
                    IdCasa = Convert.ToInt32(filaCobro["id_casa"]),
                    NombreCasa = filaCobro["nombre_casa"].ToString(),
                    Mes = mes,
                    Anno = anno,
                    Estado = filaCobro["estado"].ToString(),
                    Monto = Convert.ToDecimal(filaCobro["monto"])
                };



                // Consultar los servicios asociados al cobro.
                SqlParameter[] parametrosServicios =
                {
                    new SqlParameter("@id_cobro", SqlDbType.Int)
                    {
                        Value = id
                    }
                };

                DataTable tablaServiciosSeleccionados =
                    AccesoDatos.EjecutarConsultaConParametros(
                        "SP_ConsultarServiciosPorCobro",
                        parametrosServicios
                    );

                foreach (DataRow fila in tablaServiciosSeleccionados.Rows)
                {
                    modelo.ServiciosSeleccionados.Add(
                        Convert.ToInt32(fila["id_servicio"])
                    );
                }





                // Consultar todos los servicios activos.
                DataTable tablaServiciosActivos =
                    AccesoDatos.EjecutarConsulta(
                        "SP_ConsultarServiciosActivos"
                    );

                foreach (DataRow fila in tablaServiciosActivos.Rows)
                {
                    int idServicio =
                        Convert.ToInt32(fila["id_servicio"]);

                    modelo.Servicios.Add(new ServicioSeleccionableViewModel
                    {
                        IdServicio = idServicio,
                        Nombre = fila["nombre"].ToString(),
                        Precio = Convert.ToDecimal(fila["precio"]),
                        Seleccionado =
                            modelo.ServiciosSeleccionados.Contains(idServicio)
                    });
                }

                // Cargar los años disponibles.
                for (int anio = 2024; anio <= 2034; anio++)
                {
                    modelo.AnnosDisponibles.Add(anio);
                }

                // Cargar los meses disponibles.
                string[] nombresMeses =
                {
                    "Enero", "Febrero", "Marzo", "Abril",
                    "Mayo", "Junio", "Julio", "Agosto",
                    "Septiembre", "Octubre", "Noviembre", "Diciembre"
                };

                for (int i = 0; i < nombresMeses.Length; i++)
                {
                    modelo.MesesDisponibles.Add(
                        new KeyValuePair<int, string>(
                            i + 1,
                            nombresMeses[i]
                        )
                    );
                }

                return View(modelo);
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "No fue posible cargar el cobro: " + ex.Message;

                return RedirectToAction("Index");
            }
        }





        // Guarda los cambios realizados en un cobro.
        [HttpPost]
        [Empleado]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(EditarCobroViewModel modelo)
        {
            // Recuperar el usuario que inició sesión.
            int idUsuario = Convert.ToInt32(Session["IdPersona"]);

            // Validar que se haya seleccionado al menos un servicio.
            if (modelo.ServiciosSeleccionados == null ||
                modelo.ServiciosSeleccionados.Count == 0)
            {
                ModelState.AddModelError(
                    "ServiciosSeleccionados",
                    "Debe seleccionar al menos un servicio."
                );
            }

            // Validar el periodo.
            if (modelo.Mes.HasValue && modelo.Anno.HasValue &&
                modelo.Mes.Value >= 1 && modelo.Mes.Value <= 12)
            {
                DateTime periodoCobro =
                    new DateTime(modelo.Anno.Value, modelo.Mes.Value, 1);

                DateTime periodoActual =
                    new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

                if (periodoCobro <= periodoActual)
                {
                    ModelState.AddModelError(
                        "",
                        "El periodo debe ser posterior al mes actual."
                    );
                }
            }

            // Recuperar los servicios activos para validar la selección.
            DataTable tablaServiciosActivos =
                AccesoDatos.EjecutarConsulta(
                    "SP_ConsultarServiciosActivos"
                );

            List<int> idsServiciosActivos = new List<int>();

            foreach (DataRow fila in tablaServiciosActivos.Rows)
            {
                idsServiciosActivos.Add(
                    Convert.ToInt32(fila["id_servicio"])
                );
            }

            if (modelo.ServiciosSeleccionados != null)
            {
                foreach (int idServicio in modelo.ServiciosSeleccionados)
                {
                    if (!idsServiciosActivos.Contains(idServicio))
                    {
                        ModelState.AddModelError(
                            "ServiciosSeleccionados",
                            "Uno o más servicios seleccionados no existen o están inactivos."
                        );
                        break;
                    }
                }
            }

            // Si existen errores, recuperar los datos del formulario.
            if (!ModelState.IsValid)
            {
                return RecuperarFormularioEdicion(modelo);
            }

            try
            {
                // Construir el XML con los servicios seleccionados.
                XDocument xmlServicios = new XDocument(
                    new XElement("servicios",
                        modelo.ServiciosSeleccionados
                            .Distinct()
                            .Select(id => new XElement("id", id))
                    )
                );

                string serviciosXml =
                    xmlServicios.ToString(SaveOptions.DisableFormatting);

                // Preparar los parámetros del procedimiento.
                SqlParameter[] parametros =
                {
                    new SqlParameter("@id_cobro", SqlDbType.Int)
                    {
                        Value = modelo.IdCobro
                    },
                    new SqlParameter("@mes", SqlDbType.Int)
                    {
                        Value = modelo.Mes.Value
                    },
                    new SqlParameter("@anno", SqlDbType.Int)
                    {
                        Value = modelo.Anno.Value
                    },
                    new SqlParameter("@id_user", SqlDbType.Int)
                    {
                        Value = idUsuario
                    },
                    new SqlParameter("@servicios", SqlDbType.Xml)
                    {
                        Value = serviciosXml
                    }
                };

                // Ejecutar el procedimiento almacenado.
                DataTable resultado =
                    AccesoDatos.EjecutarConsultaConParametros(
                        "SP_ActualizarCobro",
                        parametros
                    );

                TempData["Exito"] =
                    "El cobro #" + modelo.IdCobro +
                    " fue modificado correctamente.";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Error al modificar el cobro: " + ex.Message
                );

                return RecuperarFormularioEdicion(modelo);
            }
        }

        // Recupera las listas necesarias para mostrar nuevamente
        // el formulario de edición cuando existe un error.
        private ActionResult RecuperarFormularioEdicion(
            EditarCobroViewModel modelo)
        {
            modelo.Servicios = new List<ServicioSeleccionableViewModel>();

            DataTable tablaServicios =
                AccesoDatos.EjecutarConsulta(
                    "SP_ConsultarServiciosActivos"
                );

            foreach (DataRow fila in tablaServicios.Rows)
            {
                int idServicio = Convert.ToInt32(fila["id_servicio"]);

                modelo.Servicios.Add(new ServicioSeleccionableViewModel
                {
                    IdServicio = idServicio,
                    Nombre = fila["nombre"].ToString(),
                    Precio = Convert.ToDecimal(fila["precio"]),
                    Seleccionado =
                        modelo.ServiciosSeleccionados != null &&
                        modelo.ServiciosSeleccionados.Contains(idServicio)
                });
            }

            modelo.AnnosDisponibles = new List<int>();

            for (int anno = 2024; anno <= 2034; anno++)
            {
                modelo.AnnosDisponibles.Add(anno);
            }

            string[] nombresMeses =
            {
                "Enero", "Febrero", "Marzo", "Abril",
                "Mayo", "Junio", "Julio", "Agosto",
                "Septiembre", "Octubre", "Noviembre", "Diciembre"
            };

            modelo.MesesDisponibles =
                new List<KeyValuePair<int, string>>();

            for (int i = 0; i < nombresMeses.Length; i++)
            {
                modelo.MesesDisponibles.Add(
                    new KeyValuePair<int, string>(
                        i + 1,
                        nombresMeses[i]
                    )
                );
            }

            return View("Editar", modelo);
        }







        // Elimina lógicamente un cobro pendiente.
        [HttpPost]
        [Empleado]
        [ValidateAntiForgeryToken]
        public ActionResult Eliminar(int id)
        {
            try
            {
                // Obtener el usuario autenticado.
                int idUsuario = Convert.ToInt32(Session["IdPersona"]);

                // Preparar los parámetros del procedimiento.
                SqlParameter[] parametros =
                {
                    new SqlParameter("@id_cobro", SqlDbType.Int)
                    {
                        Value = id
                    },
                    new SqlParameter("@id_user", SqlDbType.Int)
                    {
                        Value = idUsuario
                    }
                };

                // Ejecutar el procedimiento almacenado.
                AccesoDatos.EjecutarConsultaConParametros(
                    "SP_EliminarCobro",
                    parametros
                );

                TempData["Exito"] =
                    "El cobro #" + id + " fue eliminado correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "No fue posible eliminar el cobro: " + ex.Message;
            }

            return RedirectToAction("Index");
        }







        // Registra el pago de un cobro pendiente.
        [HttpPost]
        [Empleado]
        [ValidateAntiForgeryToken]
        public ActionResult Pagar(int id)
        {
            try
            {
                // Obtener el usuario que inició sesión.
                int idUsuario = Convert.ToInt32(Session["IdPersona"]);

                // Preparar los parámetros del procedimiento.
                SqlParameter[] parametros =
                {
                    new SqlParameter("@id_cobro", SqlDbType.Int)
                    {
                        Value = id
                    },
                    new SqlParameter("@id_user", SqlDbType.Int)
                    {
                        Value = idUsuario
                    }
                };

                // Ejecutar el procedimiento almacenado.
                DataTable resultado =
                    AccesoDatos.EjecutarConsultaConParametros(
                        "SP_PagarCobro",
                        parametros
                    );

                if (resultado.Rows.Count > 0)
                {
                    TempData["Exito"] =
                        "El cobro #" + id +
                        " fue pagado correctamente.";

                    return RedirectToAction("Index");
                }

                TempData["Error"] =
                    "No fue posible registrar el pago.";
            }
            catch (Exception ex)
            {
                TempData["Error"] =
                    "No fue posible pagar el cobro: " + ex.Message;
            }

            return RedirectToAction("Index");
        }










        // Muestra el formulario para crear un nuevo cobro.
        [HttpGet]
        public ActionResult Crear()
        {
            try
            {
                // Creamos el modelo principal del formulario.
                CrearCobroViewModel modelo = new CrearCobroViewModel();

                // Consultamos los clientes activos.
                DataTable tablaClientes =
                    AccesoDatos.EjecutarConsulta(
                        "SP_ConsultarPersonasActivas");

                // Convertimos los resultados en una lista de clientes.
                foreach (DataRow fila in tablaClientes.Rows)
                {
                    modelo.Clientes.Add(new PersonaSeleccionableViewModel
                    {
                        IdPersona = Convert.ToInt32(fila["id_persona"]),
                        Nombre = fila["nombre"].ToString(),
                        Apellido = fila["apellido"].ToString(),
                        Email = fila["email"].ToString()
                    });
                }

                // Consultamos los servicios activos.
                DataTable tablaServicios =
                    AccesoDatos.EjecutarConsulta(
                        "SP_ConsultarServiciosActivos");

                // Convertimos los resultados en una lista de servicios.
                foreach (DataRow fila in tablaServicios.Rows)
                {
                    modelo.Servicios.Add(new ServicioSeleccionableViewModel
                    {
                        IdServicio = Convert.ToInt32(fila["id_servicio"]),
                        Nombre = fila["nombre"].ToString(),
                        Precio = Convert.ToDecimal(fila["precio"]),
                        Seleccionado = false
                    });
                }

                // Generamos los años disponibles: 2024 a 2034.
                for (int anno = 2024; anno <= 2034; anno++)
                {
                    modelo.AnnosDisponibles.Add(anno);
                }

                // Definimos los doce meses del año.
                string[] nombresMeses =
                {
                    "Enero", "Febrero", "Marzo", "Abril",
                    "Mayo", "Junio", "Julio", "Agosto",
                    "Septiembre", "Octubre", "Noviembre", "Diciembre"
                };

                // Agregamos cada mes con su número correspondiente.
                for (int i = 0; i < nombresMeses.Length; i++)
                {
                    modelo.MesesDisponibles.Add(
                        new KeyValuePair<int, string>(
                            i + 1,
                            nombresMeses[i]));
                }


                // Identificar al usuario que inició sesión
                int idUsuario = Convert.ToInt32(Session["IdPersona"]);

                bool esEmpleado = Session["EsEmpleado"] is bool empleado && empleado;

                // Si es cliente, seleccionar automáticamente su persona
                // y cargar únicamente sus casas activas
                if (!esEmpleado)
                {
                    modelo.IdPersona = idUsuario;

                    DataTable tablaCasas = AccesoDatos.EjecutarConsultaConId(
                        "SP_ConsultarCasasPorPersona",
                        "@id_persona",
                        idUsuario
                    );

                    foreach (DataRow fila in tablaCasas.Rows)
                    {
                        modelo.Casas.Add(new CasaSeleccionableViewModel
                        {
                            IdCasa = Convert.ToInt32(fila["id_casa"]),
                            NombreCasa = fila["nombre_casa"].ToString(),
                            IdPersona = Convert.ToInt32(fila["id_persona"]),
                            MetrosCuadrados = Convert.ToInt32(fila["metros_cuadrados"]),
                            Precio = Convert.ToDecimal(fila["precio"])
                        });
                    }
                }






                // Enviamos el modelo preparado a la vista.
                return View(modelo);
            }
            catch (Exception)
            {
                // Mostramos un mensaje general si ocurre un problema.
                TempData["Error"] =
                    "No fue posible cargar el formulario de cobros.";

                return RedirectToAction("Index");
            }

        }








        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Crear(CrearCobroViewModel modelo)
        {
            // Obtener el ID del usuario que inició sesión
            int idUsuario = Convert.ToInt32(Session["IdPersona"]);

            // Identificar si el usuario es empleado
            bool esEmpleado = Session["EsEmpleado"] is bool empleado && empleado;

            // Si es cliente, utilizar su propio ID de persona.
            if (!esEmpleado)
            {
                modelo.IdPersona = idUsuario;

                // Eliminar el error de validación generado porque
                // el campo deshabilitado no fue enviado por el formulario.
                ModelState.Remove("IdPersona");
            }


            // Validar que el cliente exista y esté activo
            DataTable tablaClientes = AccesoDatos.EjecutarConsulta(
                "SP_ConsultarPersonasActivas"
            );

            bool clienteValido = false;

            foreach (DataRow fila in tablaClientes.Rows)
            {
                int idCliente = Convert.ToInt32(fila["id_persona"]);

                if (idCliente == modelo.IdPersona)
                {
                    clienteValido = true;
                    break;
                }
            }

            if (!clienteValido)
            {
                ModelState.AddModelError(
                    "IdPersona",
                    "El cliente seleccionado no existe o está inactivo."
                );
            }

            // Validar que la casa pertenezca al cliente seleccionado
            if (modelo.IdPersona.HasValue && modelo.IdCasa.HasValue)
            {
                DataTable tablaCasas = AccesoDatos.EjecutarConsultaConId(
                    "SP_ConsultarCasasPorPersona",
                    "@id_persona",
                    modelo.IdPersona.Value
                );

                bool casaValida = false;

                foreach (DataRow fila in tablaCasas.Rows)
                {
                    int idCasa = Convert.ToInt32(fila["id_casa"]);

                    if (idCasa == modelo.IdCasa.Value)
                    {
                        casaValida = true;
                        break;
                    }
                }

                if (!casaValida)
                {
                    ModelState.AddModelError(
                        "IdCasa",
                        "La casa seleccionada no pertenece al cliente o está inactiva."
                    );
                }
            }



            // Validar que se haya seleccionado al menos un servicio
            if (modelo.ServiciosSeleccionados == null ||
                modelo.ServiciosSeleccionados.Count == 0)
            {
                ModelState.AddModelError(
                    "ServiciosSeleccionados",
                    "Debe seleccionar al menos un servicio."
                );
            }

            // Validar que todos los servicios seleccionados estén activos.
            if (modelo.ServiciosSeleccionados != null &&
                modelo.ServiciosSeleccionados.Count > 0)
            {
                DataTable tablaServiciosActivos =
                    AccesoDatos.EjecutarConsulta(
                        "SP_ConsultarServiciosActivos"
                    );

                // Guardamos los identificadores de los servicios activos.
                List<int> idsServiciosActivos = new List<int>();

                foreach (DataRow fila in tablaServiciosActivos.Rows)
                {
                    idsServiciosActivos.Add(
                        Convert.ToInt32(fila["id_servicio"])
                    );
                }

                // Comprobamos cada servicio enviado desde el formulario.
                foreach (int idServicio in modelo.ServiciosSeleccionados)
                {
                    if (!idsServiciosActivos.Contains(idServicio))
                    {
                        ModelState.AddModelError(
                            "ServiciosSeleccionados",
                            "Uno o más servicios seleccionados no existen o están inactivos."
                        );

                        break;
                    }
                }

            }








            // Validar los campos del formulario
            if (!ModelState.IsValid)
            {
                // Recargar los datos necesarios para mostrar nuevamente el formulario.

                DataTable tablaServicios = AccesoDatos.EjecutarConsulta(
                    "SP_ConsultarServiciosActivos"
                );

                modelo.Servicios = new List<ServicioSeleccionableViewModel>();

                foreach (DataRow fila in tablaServicios.Rows)
                {
                    int idServicio = Convert.ToInt32(fila["id_servicio"]);

                    modelo.Servicios.Add(new ServicioSeleccionableViewModel
                    {
                        IdServicio = idServicio,
                        Nombre = fila["nombre"].ToString(),
                        Precio = Convert.ToDecimal(fila["precio"]),
                        Seleccionado = modelo.ServiciosSeleccionados != null &&
                                       modelo.ServiciosSeleccionados.Contains(idServicio)
                    });
                }

                // Recuperar los años disponibles.
                modelo.AnnosDisponibles = new List<int>();

                for (int anno = 2024; anno <= 2034; anno++)
                {
                    modelo.AnnosDisponibles.Add(anno);
                }

                // Recuperar los meses disponibles.
                string[] nombresMeses =
                {
                    "Enero", "Febrero", "Marzo", "Abril",
                    "Mayo", "Junio", "Julio", "Agosto",
                    "Septiembre", "Octubre", "Noviembre", "Diciembre"
                };

                modelo.MesesDisponibles = new List<KeyValuePair<int, string>>();

                for (int i = 0; i < nombresMeses.Length; i++)
                {
                    modelo.MesesDisponibles.Add(
                        new KeyValuePair<int, string>(i + 1, nombresMeses[i])
                    );
                }

                // Recuperar los clientes activos.
                DataTable tablaClientesRecuperados = AccesoDatos.EjecutarConsulta(
                    "SP_ConsultarPersonasActivas"
                );

                modelo.Clientes = new List<PersonaSeleccionableViewModel>();

                foreach (DataRow fila in tablaClientesRecuperados.Rows)
                {
                    modelo.Clientes.Add(new PersonaSeleccionableViewModel
                    {
                        IdPersona = Convert.ToInt32(fila["id_persona"]),
                        Nombre = fila["nombre"].ToString(),
                        Apellido = fila["apellido"].ToString(),
                        Email = fila["email"].ToString()
                    });
                }

                // Recuperar las casas del cliente seleccionado.
                modelo.Casas = new List<CasaSeleccionableViewModel>();

                if (modelo.IdPersona.HasValue)
                {
                    DataTable tablaCasas = AccesoDatos.EjecutarConsultaConId(
                        "SP_ConsultarCasasPorPersona",
                        "@id_persona",
                        modelo.IdPersona.Value
                    );

                    foreach (DataRow fila in tablaCasas.Rows)
                    {
                        modelo.Casas.Add(new CasaSeleccionableViewModel
                        {
                            IdCasa = Convert.ToInt32(fila["id_casa"]),
                            NombreCasa = fila["nombre_casa"].ToString(),
                            IdPersona = Convert.ToInt32(fila["id_persona"]),
                            MetrosCuadrados = Convert.ToInt32(fila["metros_cuadrados"]),
                            Precio = Convert.ToDecimal(fila["precio"])
                        });
                    }
                }

                return View(modelo);
            }



            try
            {
                // Construir el XML con los servicios seleccionados.
                XDocument xmlServicios = new XDocument(
                    new XElement("servicios",
                        modelo.ServiciosSeleccionados
                            .Distinct()
                            .Select(id => new XElement("id", id))
                    )
                );

                // Convertir el XML a texto.
                string serviciosXml = xmlServicios.ToString(
                    SaveOptions.DisableFormatting
                );

                // Preparar los parámetros del procedimiento almacenado.
                SqlParameter[] parametros =
                {
                    new SqlParameter("@id_casa", modelo.IdCasa.Value),
                    new SqlParameter("@mes", modelo.Mes.Value),
                    new SqlParameter("@anno", modelo.Anno.Value),
                    new SqlParameter("@id_user", idUsuario),
                    new SqlParameter("@servicios", SqlDbType.Xml)
                    {
                        Value = serviciosXml
                    }
                };

                // Ejecutar el procedimiento almacenado.
                DataTable resultado = AccesoDatos.EjecutarConsultaConParametros(
                    "SP_RegistrarCobro",
                    parametros
                );

                // Verificar que SQL Server devolvió el resultado.
                if (resultado.Rows.Count > 0)
                {
                    int idCobro = Convert.ToInt32(
                        resultado.Rows[0]["id_cobro"]
                    );

                    TempData["Exito"] =
                        "El cobro #" + idCobro +
                        " fue registrado correctamente.";

                    return RedirectToAction("Index");
                }

                ModelState.AddModelError(
                    "",
                    "No fue posible registrar el cobro."
                );
            }



            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "Error al registrar el cobro: " + ex.Message
                );

            }

            return RecuperarFormularioCobro(modelo);
        }



        // Recupera las listas necesarias para mostrar nuevamente
        // el formulario sin perder las selecciones del usuario.
        private ActionResult RecuperarFormularioCobro(
            CrearCobroViewModel modelo)
                {
                    // Recuperar servicios activos.
                    DataTable tablaServicios = AccesoDatos.EjecutarConsulta(
                        "SP_ConsultarServiciosActivos"
                    );

                    modelo.Servicios = new List<ServicioSeleccionableViewModel>();

                    foreach (DataRow fila in tablaServicios.Rows)
                    {
                        int idServicio = Convert.ToInt32(fila["id_servicio"]);

                        modelo.Servicios.Add(new ServicioSeleccionableViewModel
                        {
                            IdServicio = idServicio,
                            Nombre = fila["nombre"].ToString(),
                            Precio = Convert.ToDecimal(fila["precio"]),
                            Seleccionado = modelo.ServiciosSeleccionados != null &&
                                           modelo.ServiciosSeleccionados.Contains(idServicio)
                        });
                    }

                    // Recuperar clientes activos.
                    DataTable tablaClientes = AccesoDatos.EjecutarConsulta(
                        "SP_ConsultarPersonasActivas"
                    );

                    modelo.Clientes = new List<PersonaSeleccionableViewModel>();

                    foreach (DataRow fila in tablaClientes.Rows)
                    {
                        modelo.Clientes.Add(new PersonaSeleccionableViewModel
                        {
                            IdPersona = Convert.ToInt32(fila["id_persona"]),
                            Nombre = fila["nombre"].ToString(),
                            Apellido = fila["apellido"].ToString(),
                            Email = fila["email"].ToString()
                        });
                    }

                    // Recuperar casas del cliente seleccionado.
                    modelo.Casas = new List<CasaSeleccionableViewModel>();

                    if (modelo.IdPersona.HasValue)
                    {
                        DataTable tablaCasas = AccesoDatos.EjecutarConsultaConId(
                            "SP_ConsultarCasasPorPersona",
                            "@id_persona",
                            modelo.IdPersona.Value
                        );

                        foreach (DataRow fila in tablaCasas.Rows)
                        {
                            modelo.Casas.Add(new CasaSeleccionableViewModel
                            {
                                IdCasa = Convert.ToInt32(fila["id_casa"]),
                                NombreCasa = fila["nombre_casa"].ToString(),
                                IdPersona = Convert.ToInt32(fila["id_persona"]),
                                MetrosCuadrados = Convert.ToInt32(fila["metros_cuadrados"]),
                                Precio = Convert.ToDecimal(fila["precio"])
                            });
                        }
                    }

                    // Recuperar años disponibles.
                    modelo.AnnosDisponibles = new List<int>();

                    for (int anno = 2024; anno <= 2034; anno++)
                    {
                        modelo.AnnosDisponibles.Add(anno);
                    }

                    // Recuperar meses disponibles.
                    string[] nombresMeses =
                    {
                "Enero", "Febrero", "Marzo", "Abril",
                "Mayo", "Junio", "Julio", "Agosto",
                "Septiembre", "Octubre", "Noviembre", "Diciembre"
            };

                    modelo.MesesDisponibles = new List<KeyValuePair<int, string>>();

                    for (int i = 0; i < nombresMeses.Length; i++)
                    {
                        modelo.MesesDisponibles.Add(
                            new KeyValuePair<int, string>(i + 1, nombresMeses[i])
                        );
                    }

                    return View("Crear", modelo);
                }










        // Consulta las casas activas pertenecientes a un cliente.
        [HttpGet]
        public JsonResult ObtenerCasas(int idPersona)
        {
            try
            {

                // Recuperamos el usuario autenticado.
                int idUsuario = Convert.ToInt32(Session["IdPersona"]);

                // Identificamos si el usuario es empleado.
                bool esEmpleado =
                    Session["EsEmpleado"] is bool empleado && empleado;

                // Los clientes solamente pueden consultar sus propias casas.
                if (!esEmpleado && idPersona != idUsuario)
                {
                    return Json(
                        new { error = "No tiene permiso para consultar estas casas." },
                        JsonRequestBehavior.AllowGet);
                }



                // Consultamos las casas del cliente seleccionado.
                DataTable tabla =
                    AccesoDatos.EjecutarConsultaConId(
                        "SP_ConsultarCasasPorPersona",
                        "@id_persona",
                        idPersona);

                // Preparamos una lista para devolver los resultados.
                List<CasaSeleccionableViewModel> casas =
                    new List<CasaSeleccionableViewModel>();

                // Convertimos cada registro en un objeto CasaSeleccionableViewModel.
                foreach (DataRow fila in tabla.Rows)
                {
                    casas.Add(new CasaSeleccionableViewModel
                    {
                        IdCasa = Convert.ToInt32(fila["id_casa"]),
                        NombreCasa = fila["nombre_casa"].ToString(),
                        IdPersona = Convert.ToInt32(fila["id_persona"]),
                        MetrosCuadrados =
                            Convert.ToInt32(fila["metros_cuadrados"]),
                        Precio = Convert.ToDecimal(fila["precio"])
                    });
                }

                // Devolvemos la lista en formato JSON.
                return Json(casas, JsonRequestBehavior.AllowGet);
            }
            catch (Exception)
            {
                // Devolvemos una respuesta vacía ante un error.
                Response.StatusCode = 500;

                return Json(
                    new { error = "No fue posible consultar las casas." },
                    JsonRequestBehavior.AllowGet);
            }
        }






    }
}
