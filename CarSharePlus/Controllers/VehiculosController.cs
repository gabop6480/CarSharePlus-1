using CarSharePlus.Data;
using CarSharePlusShared.Models;
using CarSharePlusShared.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class VehiculosController : Controller
{
    private readonly ApplicationDbContext _context;

    public VehiculosController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Vehiculos
    public async Task<IActionResult> Index(string searchBrand, TipoTransmision? transmision, TipoEnergia? energia, int? anioDesde, int? anioHasta, bool? disponible)
    {
        var vehiculos = _context.Vehiculos.Include(v => v.Usuario).AsQueryable();

        if (!string.IsNullOrEmpty(searchBrand))
            vehiculos = vehiculos.Where(v => v.Marca.ToLower().Contains(searchBrand.ToLower()));

        if (transmision.HasValue)
            vehiculos = vehiculos.Where(v => v.Transmision == transmision.Value);

        if (energia.HasValue)
            vehiculos = vehiculos.Where(v => v.Energia == energia.Value);

        if (anioDesde.HasValue)
            vehiculos = vehiculos.Where(v => v.Anio >= anioDesde.Value);

        if (anioHasta.HasValue)
            vehiculos = vehiculos.Where(v => v.Anio <= anioHasta.Value);

        if (disponible.HasValue)
            vehiculos = vehiculos.Where(v => v.Disponible == disponible.Value);

        var lista = await vehiculos.AsNoTracking().ToListAsync();
        var vmLista = lista.Select(VehiculoViewModel.FromModel).ToList();

        if (vmLista.Count == 0)
            TempData["InfoMessage"] = "🚗 No hay vehículos registrados.";

        return View(vmLista);
    }

    // GET: Vehiculos/Create
    [Authorize]
    public IActionResult Create()
    {
        return View();
    }

    // POST: Vehiculos/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Create(VehiculoViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        if (await _context.Vehiculos.AnyAsync(v => v.Placa == model.Placa))
        {
            ModelState.AddModelError("Placa", "La placa ya está registrada.");
            return View(model);
        }

        var correo = User.Identity?.Name;
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);

        if (usuario == null)
        {
            TempData["ErrorMessage"] = "Usuario no encontrado.";
            return RedirectToAction("Index", "Home");
        }

        var vehiculo = model.ToModel();
        vehiculo.UsuarioId = usuario.Id; // 🔥 asignación automática

        _context.Vehiculos.Add(vehiculo);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Vehículo creado correctamente ✅";
        return RedirectToAction(nameof(MisVehiculos));
    }

    // GET: Vehiculos/Edit/5
    [Authorize]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var vehiculo = await _context.Vehiculos.FindAsync(id);
        if (vehiculo == null) return NotFound();

        var vm = VehiculoViewModel.FromModel(vehiculo);
        return View(vm);
    }

    // POST: Vehiculos/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Edit(int id, VehiculoViewModel model)
    {
        if (id != model.Id) return BadRequest("El ID no coincide con el vehículo a editar");
        if (!ModelState.IsValid) return View(model);

        var vehiculo = await _context.Vehiculos.FindAsync(id);
        if (vehiculo == null) return NotFound();

        try
        {
            vehiculo.Marca = model.Marca;
            vehiculo.Modelo = model.Modelo;
            vehiculo.Placa = model.Placa;
            vehiculo.Anio = model.Anio;
            vehiculo.Transmision = model.Transmision;
            vehiculo.Energia = model.Energia;
            vehiculo.Disponible = model.Disponible;
            vehiculo.AutonomiaKm = model.AutonomiaKm;
            vehiculo.ConsumoPorKm = model.ConsumoPorKm;
            vehiculo.TarifaPorHora = model.TarifaPorHora;
            // 🚫 UsuarioId no se cambia aquí

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Vehículo actualizado correctamente ✏️";
            return RedirectToAction(nameof(MisVehiculos));
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["ErrorMessage"] = "Conflicto de concurrencia al actualizar el vehículo.";
            return View(model);
        }
    }

    // GET: Vehiculos/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var vehiculo = await _context.Vehiculos
            .Include(v => v.Usuario)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound();

        var vm = VehiculoViewModel.FromModel(vehiculo);
        return View(vm);
    }

    // GET: Vehiculos/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var vehiculo = await _context.Vehiculos
            .Include(v => v.Usuario)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vehiculo == null) return NotFound();

        var vm = VehiculoViewModel.FromModel(vehiculo);
        return View(vm);
    }

    // POST: Vehiculos/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vehiculo = await _context.Vehiculos.FindAsync(id);
        if (vehiculo == null) return NotFound();

        if (await _context.Reservas.AnyAsync(r => r.VehiculoId == id && r.Estado == EstadoReserva.Activa))
        {
            TempData["ErrorMessage"] = "No se puede eliminar un vehículo con reservas activas.";
            return RedirectToAction(nameof(MisVehiculos));
        }

        try
        {
            _context.Vehiculos.Remove(vehiculo);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Vehículo eliminado correctamente 🗑️";
            return RedirectToAction(nameof(MisVehiculos));
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Error al eliminar vehículo: {ex.Message}";
            return RedirectToAction(nameof(MisVehiculos));
        }
    }

    // GET: Vehiculos/MisVehiculos
    [Authorize]
    public async Task<IActionResult> MisVehiculos()
    {
        var correo = User.Identity?.Name;
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Correo == correo);

        if (usuario == null)
        {
            TempData["ErrorMessage"] = "Usuario no encontrado.";
            return RedirectToAction("Index", "Home");
        }

        var vehiculos = await _context.Vehiculos
            .Where(v => v.UsuarioId == usuario.Id)
            .AsNoTracking()
            .ToListAsync();

        var vmLista = vehiculos.Select(VehiculoViewModel.FromModel).ToList();

        if (vmLista.Count == 0)
            TempData["InfoMessage"] = "🚗 No tienes vehículos registrados.";

        return View(vmLista);
    }
}
