using CarSharePlus.Data;
using CarSharePlusShared.Models;
using CarSharePlusShared.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CarSharePlus.Controllers
{
    public class ReservasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReservasController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Reservas
        public async Task<IActionResult> Index()
        {
            var reservas = await _context.Reservas
                .Include(r => r.Usuario)
                .Include(r => r.Vehiculo)
                .Include(r => r.Pagos)
                .ToListAsync();
            return View(reservas);
        }

        // GET: Reservas/Create
        public IActionResult Create()
        {
            ViewData["Usuarios"] = new SelectList(_context.Usuarios, "Id", "Nombre");
            // Dejar vacío con tipos correctos para la vista
            ViewData["Vehiculos"] = new SelectList(Enumerable.Empty<Vehiculo>(), "Id", "Placa");
            return View(new ReservaViewModel());
        }


        // POST: Reservas/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReservaViewModel vm)
        {
            // Validación server-side básica de fechas
            if (vm.FechaFin <= vm.FechaInicio)
            {
                ModelState.AddModelError(nameof(vm.FechaFin), "La fecha de fin debe ser posterior a la fecha de inicio.");
            }

            // Calcular monto en el viewmodel antes de validar
            if (vm.VehiculoId != 0 && vm.FechaFin > vm.FechaInicio)
            {
                var vehiculoTmp = await _context.Vehiculos.FindAsync(vm.VehiculoId);
                if (vehiculoTmp != null)
                {
                    vm.MontoPago = Math.Round((decimal)(vm.FechaFin - vm.FechaInicio).TotalHours * vehiculoTmp.TarifaPorHora, 2);
                }
            }

            ModelState.Remove(nameof(vm.MontoPago));
            TryValidateModel(vm);

            if (!ModelState.IsValid)
            {
                // Opcional: registrar errores para depuración
                var errores = ModelState.Where(m => m.Value.Errors.Any())
                                        .Select(m => new { Campo = m.Key, Errores = m.Value.Errors.Select(e => e.ErrorMessage) });
                // logger?.LogWarning("ModelState inválido en Create: {@Errores}", errores);

                ViewData["Usuarios"] = new SelectList(_context.Usuarios, "Id", "Nombre", vm.UsuarioId);
                ViewData["Vehiculos"] = new SelectList(
                    _context.Vehiculos.Where(v => v.UsuarioId == vm.UsuarioId),
                    "Id", "Placa", vm.VehiculoId
                );
                return View(vm);
            }

            var reserva = vm.ToModel();

            // Conflicto de fechas (async)
            var existeConflicto = await _context.Reservas.AnyAsync(r =>
                r.VehiculoId == reserva.VehiculoId &&
                r.Estado == EstadoReserva.Activa &&
                !(reserva.FechaFin <= r.FechaInicio || reserva.FechaInicio >= r.FechaFin)
            );

            if (existeConflicto)
            {
                ModelState.AddModelError("", "El vehículo ya está reservado en ese rango de fechas.");
                ViewData["Usuarios"] = new SelectList(_context.Usuarios, "Id", "Nombre", vm.UsuarioId);
                ViewData["Vehiculos"] = new SelectList(
                    _context.Vehiculos.Where(v => v.UsuarioId == vm.UsuarioId),
                    "Id", "Placa", vm.VehiculoId
                );
                return View(vm);
            }

            // Estado (usar UTC si tu app lo requiere)
            var now = DateTime.UtcNow;
            reserva.Estado = reserva.FechaInicio > now ? EstadoReserva.Pendiente :
                             reserva.FechaFin < now ? EstadoReserva.Finalizada :
                             EstadoReserva.Activa;

            // Recalcular monto en la entidad por seguridad y redondear
            var vehiculo = await _context.Vehiculos.FindAsync(reserva.VehiculoId);
            if (vehiculo != null)
            {
                var horas = (reserva.FechaFin - reserva.FechaInicio).TotalHours;
                reserva.MontoPago = Math.Round((decimal)horas * vehiculo.TarifaPorHora, 2);
            }

            try
            {
                _context.Reservas.Add(reserva);
                await _context.SaveChangesAsync();

                var pago = new Pago
                {
                    ReservaId = reserva.Id,
                    Monto = reserva.MontoPago,
                    FechaPago = DateTime.UtcNow
                };
                _context.Pagos.Add(pago);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // logger?.LogError(ex, "Error guardando reserva");
                ModelState.AddModelError("", "Ocurrió un error al guardar la reserva. Intenta nuevamente.");
                ViewData["Usuarios"] = new SelectList(_context.Usuarios, "Id", "Nombre", vm.UsuarioId);
                ViewData["Vehiculos"] = new SelectList(
                    _context.Vehiculos.Where(v => v.UsuarioId == vm.UsuarioId),
                    "Id", "Placa", vm.VehiculoId
                );
                return View(vm);
            }

            TempData["SuccessMessage"] = "Reserva y pago creados correctamente.";
            return RedirectToAction(nameof(Index));
        }



        // GET: Reservas/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var reserva = await _context.Reservas
                .Include(r => r.Usuario)
                .Include(r => r.Vehiculo)
                .Include(r => r.Pagos)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reserva == null) return NotFound();

            var vm = ReservaViewModel.FromModel(reserva);

            ViewData["Usuarios"] = new SelectList(_context.Usuarios, "Id", "Nombre", vm.UsuarioId);
            ViewData["Vehiculos"] = new SelectList(
                _context.Vehiculos.Where(v => v.UsuarioId == vm.UsuarioId),
                "Id", "Placa", vm.VehiculoId
            );

            return View(vm);
        }

        // POST: Reservas/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ReservaViewModel vm)
        {
            // Validación fechas
            if (vm.FechaFin <= vm.FechaInicio)
            {
                ModelState.AddModelError(nameof(vm.FechaFin), "La fecha de fin debe ser posterior a la fecha de inicio.");
            }

            if (vm.VehiculoId != 0 && vm.FechaFin > vm.FechaInicio)
            {
                var vehTmp = await _context.Vehiculos.FindAsync(vm.VehiculoId);
                if (vehTmp != null)
                    vm.MontoPago = Math.Round((decimal)(vm.FechaFin - vm.FechaInicio).TotalHours * vehTmp.TarifaPorHora, 2);
            }

            ModelState.Remove(nameof(vm.MontoPago));
            TryValidateModel(vm);

            if (!ModelState.IsValid)
            {
                ViewData["Usuarios"] = new SelectList(_context.Usuarios, "Id", "Nombre", vm.UsuarioId);
                ViewData["Vehiculos"] = new SelectList(
                    _context.Vehiculos.Where(v => v.UsuarioId == vm.UsuarioId),
                    "Id", "Placa", vm.VehiculoId
                );
                return View(vm);
            }

            var reserva = await _context.Reservas
                .Include(r => r.Vehiculo)
                .FirstOrDefaultAsync(r => r.Id == vm.Id);

            if (reserva == null) return NotFound();

            bool fechasCambiaron = reserva.FechaInicio != vm.FechaInicio || reserva.FechaFin != vm.FechaFin;
            bool vehiculoCambio = reserva.VehiculoId != vm.VehiculoId;

            reserva.FechaInicio = vm.FechaInicio;
            reserva.FechaFin = vm.FechaFin;
            reserva.UbicacionInicio = vm.UbicacionInicio;
            reserva.UbicacionFin = vm.UbicacionFin;
            reserva.Estado = vm.Estado;
            reserva.VehiculoId = vm.VehiculoId;

            var vehiculo = await _context.Vehiculos.FindAsync(reserva.VehiculoId);
            if (vehiculo != null)
            {
                var horas = (reserva.FechaFin - reserva.FechaInicio).TotalHours;
                reserva.MontoPago = Math.Round((decimal)horas * vehiculo.TarifaPorHora, 2);
            }

            if (fechasCambiaron || vehiculoCambio)
            {
                decimal multa = 10m;
                reserva.MontoPago += multa;
            }

            try
            {
                _context.Update(reserva);
                await _context.SaveChangesAsync();

                var pago = await _context.Pagos.FirstOrDefaultAsync(p => p.ReservaId == reserva.Id);
                if (pago != null)
                {
                    pago.Monto = reserva.MontoPago;
                    pago.FechaPago = DateTime.UtcNow;
                    _context.Update(pago);
                    await _context.SaveChangesAsync();
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                // logger?.LogWarning("Concurrency issue editing reserva {Id}", vm.Id);
                ModelState.AddModelError("", "La reserva fue modificada por otro usuario. Vuelve a cargar la página e intenta de nuevo.");
                ViewData["Usuarios"] = new SelectList(_context.Usuarios, "Id", "Nombre", vm.UsuarioId);
                ViewData["Vehiculos"] = new SelectList(
                    _context.Vehiculos.Where(v => v.UsuarioId == vm.UsuarioId),
                    "Id", "Placa", vm.VehiculoId
                );
                return View(vm);
            }

            TempData["SuccessMessage"] = "Reserva actualizada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Reservas/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var reserva = await _context.Reservas
                .Include(r => r.Usuario)
                .Include(r => r.Vehiculo)
                .Include(r => r.Pagos)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reserva == null) return NotFound();
            return View(reserva);
        }

        // POST: Reservas/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // Usar transacción para consistencia
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Volver a cargar la reserva y sus pagos desde la BD (asegura que están en el contexto actual)
                var reserva = await _context.Reservas
                    .Include(r => r.Pagos)
                    .FirstOrDefaultAsync(r => r.Id == id);

                if (reserva == null)
                {
                    // Ya fue eliminada por otro proceso
                    TempData["ErrorMessage"] = "La reserva ya no existe o fue eliminada por otro usuario.";
                    return RedirectToAction(nameof(Index));
                }

                // Si hay pagos asociados, eliminarlos explícitamente
                if (reserva.Pagos != null && reserva.Pagos.Any())
                {
                    _context.Pagos.RemoveRange(reserva.Pagos);
                }

                // Eliminar la reserva
                _context.Reservas.Remove(reserva);

                // Guardar cambios
                await _context.SaveChangesAsync();

                // Confirmar transacción
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Reserva y pagos eliminados correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                // Ocurrió una condición de concurrencia: recargar y notificar
                await transaction.RollbackAsync();

                // Opcional: intentar recargar y comprobar estado actual
                var exists = await _context.Reservas.AnyAsync(r => r.Id == id);
                if (!exists)
                {
                    TempData["ErrorMessage"] = "La reserva ya fue eliminada por otro usuario.";
                    return RedirectToAction(nameof(Index));
                }

                TempData["ErrorMessage"] = "No se pudo eliminar la reserva porque los datos cambiaron. Vuelve a intentarlo.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                // logger?.LogError(ex, "Error eliminando reserva {Id}", id);
                TempData["ErrorMessage"] = "Ocurrió un error al eliminar la reserva. Intenta nuevamente.";
                return RedirectToAction(nameof(Index));
            }
        }


        // GET: Reservas/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var reserva = await _context.Reservas
                .Include(r => r.Usuario)
                .Include(r => r.Vehiculo)
                .Include(r => r.Pagos)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reserva == null) return NotFound();
            return View(reserva);
        }

        // AJAX: Obtener vehículos por usuario
        [HttpGet]
        public JsonResult GetVehiculosPorUsuario(int usuarioId)
        {
            var vehiculos = _context.Vehiculos
                .Where(v => v.UsuarioId == usuarioId)
                .Select(v => new
                {
                    id = v.Id,
                    placa = v.Placa,
                    marca = v.Marca,
                    modelo = v.Modelo,
                    autonomia = v.AutonomiaKm,
                    consumo = v.ConsumoPorKm,
                    tarifa = v.TarifaPorHora
                }).ToList();

            return Json(vehiculos);
        }

        // GET: Reservas/MisReservas
        [Authorize(Roles = "User")]
        public async Task<IActionResult> MisReservas()
        {
            var correo = User.Identity?.Name;
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);

            if (usuario == null)
            {
                TempData["ErrorMessage"] = "Usuario no encontrado.";
                return RedirectToAction("Index", "Home");
            }

            var reservas = await _context.Reservas
                .Where(r => r.UsuarioId == usuario.Id)
                .Include(r => r.Vehiculo)
                .Include(r => r.Pagos)
                .AsNoTracking()
                .ToListAsync();

            if (!reservas.Any())
            {
                TempData["InfoMessage"] = "📅 No tienes reservas registradas.";
            }

            return View(reservas);
        }

    }
}
