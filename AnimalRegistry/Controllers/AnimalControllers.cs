using AnimalRegistry.Data;
using AnimalRegistry.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Dynamic;

namespace AnimalRegistry.Controllers
{
    [Authorize]
    public class AnimalsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AnimalsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // LISTA AKTYWNYCH ZWIERZĄT
        public async Task<IActionResult> Index(string sortOrder)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            ViewData["CurrentSort"] = sortOrder;
            ViewData["NamesSortParm"] = String.IsNullOrEmpty(sortOrder) ? "species_desc" : "";
            ViewData["SpeciesSortParm"] = String.IsNullOrEmpty(sortOrder) ? "species_desc" : "";
            ViewData["BreedSortParm"] = String.IsNullOrEmpty(sortOrder) ? "species_desc" : "";
            ViewData["NumberSortParm"] = sortOrder == "Number" ? "number_desc" : "Number";
            ViewData["OwnerSortParm"] = sortOrder == "Owner" ? "owner_desc" : "Owner";
            ViewData["StatusSortParm"] = sortOrder == "Status" ? "status_desc" : "Status";

            var query = _context.Animals
                .Include(a => a.Owner)
                .Where(a => a.Status != AnimalStatus.Archived);

            
            bool isUrzednik = await _userManager.IsInRoleAsync(user, "Administrator") ||
                              await _userManager.IsInRoleAsync(user, "Administrator");

            if (!isUrzednik)
            {
                query = query.Where(a => a.OwnerId == user.Id);
            }

            query = sortOrder switch
            {
                "species_desc" => query.OrderByDescending(a => a.Species),
                "Number" => query.OrderBy(a => a.IdentificationNumber),
                "number_desc" => query.OrderByDescending(a => a.IdentificationNumber),
                "Owner" => query.OrderBy(a => a.Owner.UserName),
                "owner_desc" => query.OrderByDescending(a => a.Owner.UserName),
                "Status" => query.OrderBy(a => a.Status),
                "status_desc" => query.OrderByDescending(a => a.Status),
                _ => query.OrderBy(a => a.Species),
            };

            return View(await query.ToListAsync());
        }

        // LISTA ArchivedCH
        public async Task<IActionResult> ArchivedIndex(string sortOrder)
        {
            var user = await _userManager.GetUserAsync(User);
            bool isUrzednik = await _userManager.IsInRoleAsync(user, "Administrator") ||
                              await _userManager.IsInRoleAsync(user, "Administrator");

            if (!isUrzednik) return Forbid();

            ViewData["NumberSortParm"] = String.IsNullOrEmpty(sortOrder) ? "number_desc" : "";
            ViewData["OwnerSortParm"] = sortOrder == "Owner" ? "owner_desc" : "Owner";

            var archivedQuery = _context.Animals
                .Include(a => a.Owner)
                .Where(a => a.Status == AnimalStatus.Archived);

            // Logika sortowania
            archivedQuery = sortOrder switch
            {
                "number_desc" => archivedQuery.OrderByDescending(a => a.IdentificationNumber),
                "Owner" => archivedQuery.OrderBy(a => a.Owner.UserName),
                "owner_desc" => archivedQuery.OrderByDescending(a => a.Owner.UserName),
                _ => archivedQuery.OrderBy(a => a.IdentificationNumber),
            };

            return View(await archivedQuery.ToListAsync());
        }

        // SZCZEGÓŁY I HISTORIA
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var animal = await _context.Animals
                .Include(a => a.Owner)
                .Include(a => a.History)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (animal == null) return NotFound();

            return View(animal);
        }

        //  REJESTRACJA (GET)
        public IActionResult Create()
        {
            return View(new Animal());
        }

        // REJESTRACJA (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Animal animal, IFormFile? pdfFile)
        {
            ModelState.Remove("Owner");
            ModelState.Remove("OwnerId");
            ModelState.Remove("History");

            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                animal.OwnerId = user.Id;
                animal.Status = AnimalStatus.Waiting;

                if (pdfFile != null && pdfFile.Length > 0)
                {
                    animal.VeterinaryCertificateUrl = await SaveFile(pdfFile);
                }

                _context.Animals.Add(animal);
                await _context.SaveChangesAsync();

                _context.AnimalHistories.Add(new AnimalHistory
                {
                    AnimalId = animal.Id,
                    ChangeDescription = "An animal with a veterinary document has been registered.",
                    ChangeDate = DateTime.Now
                });
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            return View(animal);
        }

        //  EDYCJA (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var animal = await _context.Animals.FindAsync(id);
            if (animal == null) return NotFound();

            if (animal.Status == AnimalStatus.Archived)
            {
                TempData["ErrorMessage"] = "You cannot edit an archived record.";
                return RedirectToAction(nameof(Index));
            }

            return View(animal);
        }

        //  EDYCJA (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Animal animal, IFormFile? pdfFile)
        {

            if (id != animal.Id) return NotFound();

            var original = await _context.Animals.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            if (original == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            bool isUrzednik = await _userManager.IsInRoleAsync(user, "Administrator") ||
                              await _userManager.IsInRoleAsync(user, "Administrator");

            animal.OwnerId = original.OwnerId;
            if (!isUrzednik) animal.Status = original.Status;

            if (original.Status == AnimalStatus.Approved && !isUrzednik)
            {
                animal.Species = original.Species;
                animal.IdentificationNumber = original.IdentificationNumber;

            }

            ModelState.Remove("Owner");
            ModelState.Remove("OwnerId");
            ModelState.Remove("History");

            if (ModelState.IsValid)
            {

                try
                {
                    List<string> changes = new List<string>();

                    if (pdfFile != null && pdfFile.Length > 0)
                    {
                        animal.VeterinaryCertificateUrl = await SaveFile(pdfFile);
                        changes.Add("Updated PDF document");
                    }
                    else
                    {
                        animal.VeterinaryCertificateUrl = original.VeterinaryCertificateUrl;
                    }

                    if (original.Species != animal.Species) changes.Add($"Gatunek: '{original.Species}' -> '{animal.Species}'");
                    if (original.IdentificationNumber != animal.IdentificationNumber) changes.Add($"Nr ident.: '{original.IdentificationNumber}' -> '{animal.IdentificationNumber}'");
                    if (original.DateOfBirth.Date != animal.DateOfBirth.Date) changes.Add($"Data ur.: {original.DateOfBirth.ToShortDateString()} -> {animal.DateOfBirth.ToShortDateString()}");
                    if (original.DateOfDeath != animal.DateOfDeath) changes.Add($"Data zgonu: {(original.DateOfDeath?.ToShortDateString() ?? "brak")} -> {(animal.DateOfDeath?.ToShortDateString() ?? "brak")}");
                    if (original.Status != animal.Status) changes.Add($"Status: {original.Status} -> {animal.Status}");

                    _context.Entry(animal).State = EntityState.Modified;

                    if (changes.Any())
                    {

                        _context.AnimalHistories.Add(new AnimalHistory
                        {
                            AnimalId = animal.Id,
                            ChangeDescription = $"Edycja ({user.UserName}): " + string.Join(", ", changes),
                            ChangeDate = DateTime.Now
                        });
                        await _context.SaveChangesAsync();
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Animals.Any(e => e.Id == animal.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(animal);
        }

        // ARCHIWIZACJA
        public async Task<IActionResult> Archive(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            bool isUrzednik = await _userManager.IsInRoleAsync(user, "Administrator") ||
                              await _userManager.IsInRoleAsync(user, "Employee");

            if (!isUrzednik) return Forbid();

            var animal = await _context.Animals.FindAsync(id);
            if (animal == null) return NotFound();

            animal.Status = AnimalStatus.Archived;

            _context.AnimalHistories.Add(new AnimalHistory
            {
                AnimalId = animal.Id,
                ChangeDescription = "The animal has been archived.",
                ChangeDate = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> SaveFile(IFormFile file)
        {
            string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
            string uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

            if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

            string filePath = Path.Combine(uploadDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }
            return fileName;
        }


        // Sortowanie
        [Authorize(Roles = "Administrator,Administrator")]
        public async Task<IActionResult> Dashboard()
        {
          
            ViewBag.StatusStats = await _context.Animals
                .GroupBy(a => a.Status)
                .Select(g => new { Name = g.Key.ToString(), Count = g.Count() })
                .ToListAsync();

            ViewBag.SpeciesStats = await _context.Animals
                .Where(a => a.Status == AnimalStatus.Approved)
                .GroupBy(a => a.Species)
                .Select(g => new { Species = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToListAsync();

          
            ViewData["TotalCount"] = await _context.Animals.CountAsync();

            return View();
        }


    }



}       