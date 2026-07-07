using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MessManagement.Data;
using MessManagement.Models;
using System.Security.Claims;

namespace MessManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MenuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MenuController> _logger;

        public MenuController(ApplicationDbContext context, ILogger<MenuController> logger)
        {
            _context = context;
            _logger = logger;
            _logger.LogInformation("MenuController initialized");
        }

        // Helper method to get view path
        private string ViewPath(string viewName)
        {
            return $"~/Views/Admin/Menu/{viewName}.cshtml";
        }

        // GET: Menu/Index
        public async Task<IActionResult> Index()
        {
            try
            {
                _logger.LogInformation("MenuController.Index() - Loading menu items");

                // Simple query first
                var menuItems = await _context.MenuItems.ToListAsync();

                _logger.LogInformation($"Successfully loaded {menuItems.Count} menu items");

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value ?? "Admin";
                ViewData["UserName"] = User.FindFirst("FullName")?.Value ?? "Administrator";

                return View(ViewPath("Index"), menuItems);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"MenuController.Index ERROR: {ex.Message}");

                // Show user-friendly error
                TempData["ErrorMessage"] = "Unable to load menu items. The database might be empty or unavailable.";

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value ?? "Admin";
                ViewData["UserName"] = User.FindFirst("FullName")?.Value ?? "Administrator";

                return View(ViewPath("Index"), new List<MenuItem>());
            }
        }

        // GET: Menu/Create
        public IActionResult Create()
        {
            ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
            ViewData["UserName"] = User.FindFirst("FullName")?.Value;

            // Add dropdown options for view
            ViewData["DaysList"] = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
            ViewData["MealTypes"] = new List<string> { "Breakfast", "Lunch", "Dinner" };

            return View(ViewPath("Create"), new MenuItem());
        }

        // POST: Menu/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MenuItem menuItem)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    menuItem.CreatedAt = DateTime.Now;
                    menuItem.IsActive = true;

                    _context.Add(menuItem);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Menu item added successfully!";
                    return RedirectToAction(nameof(Index));
                }

                // If validation fails, return to view with data
                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["DaysList"] = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                ViewData["MealTypes"] = new List<string> { "Breakfast", "Lunch", "Dinner" };

                return View(ViewPath("Create"), menuItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating menu item");
                TempData["ErrorMessage"] = "Error creating menu item.";

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["DaysList"] = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                ViewData["MealTypes"] = new List<string> { "Breakfast", "Lunch", "Dinner" };

                return View(ViewPath("Create"), menuItem);
            }
        }

        // GET: Menu/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Menu item ID is required.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var menuItem = await _context.MenuItems.FindAsync(id);
                if (menuItem == null)
                {
                    TempData["ErrorMessage"] = "Menu item not found.";
                    return RedirectToAction(nameof(Index));
                }

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["DaysList"] = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                ViewData["MealTypes"] = new List<string> { "Breakfast", "Lunch", "Dinner" };

                return View(ViewPath("Edit"), menuItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading menu item for edit");
                TempData["ErrorMessage"] = "Error loading menu item.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Menu/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, MenuItem menuItem)
        {
            if (id != menuItem.MenuItemId)
            {
                TempData["ErrorMessage"] = "Invalid menu item ID.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                if (ModelState.IsValid)
                {
                    var existingItem = await _context.MenuItems.FindAsync(id);
                    if (existingItem == null)
                    {
                        TempData["ErrorMessage"] = "Menu item not found.";
                        return RedirectToAction(nameof(Index));
                    }

                    existingItem.Name = menuItem.Name;
                    existingItem.Price = menuItem.Price;
                    existingItem.Type = menuItem.Type;
                    existingItem.DayOfWeek = menuItem.DayOfWeek;
                    existingItem.IsActive = menuItem.IsActive;

                    _context.Update(existingItem);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Menu item updated successfully!";
                    return RedirectToAction(nameof(Index));
                }

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["DaysList"] = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                ViewData["MealTypes"] = new List<string> { "Breakfast", "Lunch", "Dinner" };

                return View(ViewPath("Edit"), menuItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating menu item");
                TempData["ErrorMessage"] = "Error updating menu item.";

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["DaysList"] = new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                ViewData["MealTypes"] = new List<string> { "Breakfast", "Lunch", "Dinner" };

                return View(ViewPath("Edit"), menuItem);
            }
        }

        // GET: Menu/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                TempData["ErrorMessage"] = "Menu item ID is required.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var menuItem = await _context.MenuItems
                    .FirstOrDefaultAsync(m => m.MenuItemId == id);

                if (menuItem == null)
                {
                    TempData["ErrorMessage"] = "Menu item not found.";
                    return RedirectToAction(nameof(Index));
                }

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;

                return View(ViewPath("Delete"), menuItem);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading menu item for deletion");
                TempData["ErrorMessage"] = "Error loading menu item.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Menu/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var menuItem = await _context.MenuItems.FindAsync(id);
                if (menuItem != null)
                {
                    menuItem.IsActive = false;
                    _context.Update(menuItem);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Menu item deactivated successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] = "Menu item not found.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting menu item");
                TempData["ErrorMessage"] = "Error deleting menu item.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Menu/Weekly
        public async Task<IActionResult> Weekly()
        {
            try
            {
                var menuItems = await _context.MenuItems
                    .Where(m => m.IsActive)
                    .OrderBy(m => m.DayOfWeek)
                    .ThenBy(m => m.Type)
                    .ToListAsync();

                // Group by day of week
                var weeklyMenu = menuItems
                    .GroupBy(m => m.DayOfWeek)
                    .OrderBy(g => g.Key)
                    .ToDictionary(g => g.Key, g => g.ToList());

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["DaysOfWeek"] = new List<string>
                {
                    "Monday", "Tuesday", "Wednesday", "Thursday",
                    "Friday", "Saturday", "Sunday"
                };

                return View(ViewPath("Weekly"), weeklyMenu);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading weekly menu");
                TempData["ErrorMessage"] = "Error loading weekly menu.";
                return View(ViewPath("Weekly"), new Dictionary<string, List<MenuItem>>());
            }
        }

        // GET: Menu/GenerateWeekly
        public IActionResult GenerateWeekly()
        {
            ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
            ViewData["UserName"] = User.FindFirst("FullName")?.Value;

            return View(ViewPath("GenerateWeekly"));
        }

        // POST: Menu/GenerateWeekly
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateWeekly(string template)
        {
            try
            {
                // Get all active items
                var existingItems = await _context.MenuItems
                    .Where(m => m.IsActive)
                    .ToListAsync();

                // Deactivate existing items
                foreach (var item in existingItems)
                {
                    item.IsActive = false;
                }

                // Generate new weekly menu based on template
                var weeklyMenu = GenerateWeeklyMenu(template);

                // Add new menu items
                foreach (var item in weeklyMenu)
                {
                    item.CreatedAt = DateTime.Now;
                    item.IsActive = true;
                    _context.Add(item);
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Weekly menu generated successfully using {template} template!";
                return RedirectToAction(nameof(Weekly));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating weekly menu");
                TempData["ErrorMessage"] = "Error generating weekly menu.";

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;

                return View(ViewPath("GenerateWeekly"));
            }
        }

        private List<MenuItem> GenerateWeeklyMenu(string template)
        {
            var menuItems = new List<MenuItem>();
            var daysOfWeek = new List<string>
            {
                "Monday", "Tuesday", "Wednesday", "Thursday",
                "Friday", "Saturday", "Sunday"
            };

            // Different templates
            var breakfastItems = new List<(string, decimal)>
            {
                ("Paratha with Egg", 50),
                ("Halwa Puri", 80),
                ("Anda Paratha", 60),
                ("Channa Puri", 70),
                ("French Toast", 40),
                ("Omelette with Toast", 55),
                ("Pancakes", 45)
            };

            var lunchItems = new List<(string, decimal)>
            {
                ("Chicken Biryani", 150),
                ("Beef Pulao", 120),
                ("Chicken Karahi", 180),
                ("Daal Chawal", 80),
                ("Sabzi with Roti", 90),
                ("Fish Curry with Rice", 140),
                ("Mutton Handi", 200)
            };

            var dinnerItems = new List<(string, decimal)>
            {
                ("Chicken Tikka", 120),
                ("Daal Mash with Roti", 85),
                ("Chicken Rolls", 100),
                ("Mix Sabzi", 75),
                ("Pasta", 90),
                ("Chicken Soup with Bread", 70),
                ("BBQ Platter", 150)
            };

            // Vegetarian options
            var vegLunchItems = new List<(string, decimal)>
            {
                ("Vegetable Biryani", 120),
                ("Daal Chawal", 80),
                ("Palak Paneer", 150),
                ("Mixed Vegetables", 90),
                ("Chana Masala", 100),
                ("Vegetable Pulao", 110),
                ("Aloo Gobi", 85)
            };

            var vegDinnerItems = new List<(string, decimal)>
            {
                ("Vegetable Soup", 60),
                ("Paneer Tikka", 130),
                ("Vegetable Rolls", 85),
                ("Mixed Sabzi", 75),
                ("Pasta", 90),
                ("Corn Soup", 70),
                ("Vegetable Platter", 120)
            };

            for (int i = 0; i < daysOfWeek.Count; i++)
            {
                // Breakfast (same for all templates)
                menuItems.Add(new MenuItem
                {
                    Name = breakfastItems[i % breakfastItems.Count].Item1,
                    Price = breakfastItems[i % breakfastItems.Count].Item2,
                    Type = "Breakfast",
                    DayOfWeek = daysOfWeek[i]
                });

                // Lunch based on template
                if (template == "vegetarian")
                {
                    menuItems.Add(new MenuItem
                    {
                        Name = vegLunchItems[i % vegLunchItems.Count].Item1,
                        Price = vegLunchItems[i % vegLunchItems.Count].Item2,
                        Type = "Lunch",
                        DayOfWeek = daysOfWeek[i]
                    });
                }
                else
                {
                    menuItems.Add(new MenuItem
                    {
                        Name = lunchItems[i % lunchItems.Count].Item1,
                        Price = lunchItems[i % lunchItems.Count].Item2,
                        Type = "Lunch",
                        DayOfWeek = daysOfWeek[i]
                    });
                }

                // Dinner based on template
                if (template == "vegetarian")
                {
                    menuItems.Add(new MenuItem
                    {
                        Name = vegDinnerItems[i % vegDinnerItems.Count].Item1,
                        Price = vegDinnerItems[i % vegDinnerItems.Count].Item2,
                        Type = "Dinner",
                        DayOfWeek = daysOfWeek[i]
                    });
                }
                else
                {
                    menuItems.Add(new MenuItem
                    {
                        Name = dinnerItems[i % dinnerItems.Count].Item1,
                        Price = dinnerItems[i % dinnerItems.Count].Item2,
                        Type = "Dinner",
                        DayOfWeek = daysOfWeek[i]
                    });
                }
            }

            return menuItems;
        }

        // GET: Menu/Search
        public async Task<IActionResult> Search(string searchTerm, string type, string day)
        {
            try
            {
                var query = _context.MenuItems.Where(m => m.IsActive);

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query = query.Where(m => m.Name.Contains(searchTerm));
                }

                if (!string.IsNullOrEmpty(type) && type != "All")
                {
                    query = query.Where(m => m.Type == type);
                }

                if (!string.IsNullOrEmpty(day) && day != "All")
                {
                    query = query.Where(m => m.DayOfWeek == day);
                }

                var menuItems = await query
                    .OrderBy(m => m.DayOfWeek)
                    .ThenBy(m => m.Type)
                    .ToListAsync();

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["SearchTerm"] = searchTerm;
                ViewData["SelectedType"] = type;
                ViewData["SelectedDay"] = day;
                ViewData["DaysList"] = new List<string> { "All", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
                ViewData["MealTypes"] = new List<string> { "All", "Breakfast", "Lunch", "Dinner" };

                return View(ViewPath("Index"), menuItems);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching menu items");
                TempData["ErrorMessage"] = "Error searching menu items.";

                ViewData["UserRole"] = User.FindFirst(ClaimTypes.Role)?.Value;
                ViewData["UserName"] = User.FindFirst("FullName")?.Value;

                return View(ViewPath("Index"), new List<MenuItem>());
            }
        }

        // DEBUG ACTIONS - REMOVE IN PRODUCTION

        [AllowAnonymous]
        [Route("test-db")]
        public async Task<IActionResult> TestDb()
        {
            var results = new List<string>();

            try
            {
                // Test 1: Can we connect?
                results.Add($"Database can connect: {await _context.Database.CanConnectAsync()}");

                // Test 2: Try simple query
                var count = await _context.MenuItems.CountAsync();
                results.Add($"MenuItems count: {count}");

                // Test 3: Try to get data
                var items = await _context.MenuItems.Take(5).ToListAsync();
                results.Add($"Got {items.Count} items");

                foreach (var item in items)
                {
                    results.Add($"- {item.Name}: Rs {item.Price}");
                }

                // Test 4: Check table structure
                var tableName = _context.Model.FindEntityType(typeof(MenuItem))?.GetTableName();
                results.Add($"Table name: {tableName}");
            }
            catch (Exception ex)
            {
                results.Add($"ERROR: {ex.Message}");
                results.Add($"Inner Exception: {ex.InnerException?.Message}");
                results.Add($"Stack Trace: {ex.StackTrace}");
            }

            return Content(string.Join("<br>", results));
        }

        [AllowAnonymous]
        [Route("add-sample-data")]
        public async Task<IActionResult> AddSampleData()
        {
            try
            {
                // Check if table is empty
                var count = await _context.MenuItems.CountAsync();

                if (count == 0)
                {
                    // Add sample menu items
                    var sampleItems = new List<MenuItem>
                    {
                        new MenuItem
                        {
                            Name = "Paratha with Egg",
                            Price = 50,
                            Type = "Breakfast",
                            DayOfWeek = "Monday",
                            CreatedAt = DateTime.Now,
                            IsActive = true
                        },
                        new MenuItem
                        {
                            Name = "Chicken Biryani",
                            Price = 150,
                            Type = "Lunch",
                            DayOfWeek = "Monday",
                            CreatedAt = DateTime.Now,
                            IsActive = true
                        },
                        new MenuItem
                        {
                            Name = "Chicken Tikka",
                            Price = 120,
                            Type = "Dinner",
                            DayOfWeek = "Monday",
                            CreatedAt = DateTime.Now,
                            IsActive = true
                        }
                    };

                    await _context.MenuItems.AddRangeAsync(sampleItems);
                    await _context.SaveChangesAsync();

                    return Content($"Added {sampleItems.Count} sample menu items successfully!");
                }
                else
                {
                    return Content($"Table already has {count} items. No sample data added.");
                }
            }
            catch (Exception ex)
            {
                return Content($"Error: {ex.Message}");
            }
        }
    }
}