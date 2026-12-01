using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Models;

namespace PharmaNova.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext db)
        {
            if (!await db.UserRoles.AnyAsync())
            {
                db.UserRoles.AddRange(
                    new UserRole { RoleName = "Admin", Description = "Full access to all features", IsSystem = true },
                    new UserRole { RoleName = "Cashier", Description = "Sales operations" }
                );
                await db.SaveChangesAsync();
            }

            var adminRole = await db.UserRoles.FirstOrDefaultAsync(r => r.RoleName == "Admin");
            if (adminRole == null)
            {
                adminRole = new UserRole
                {
                    RoleName = "Admin",
                    Description = "Full access to all features",
                    IsSystem = true
                };
                db.UserRoles.Add(adminRole);
                await db.SaveChangesAsync();
            }
            else if (!adminRole.IsSystem || !adminRole.IsActive)
            {
                adminRole.IsSystem = true;
                adminRole.IsActive = true;
                await db.SaveChangesAsync();
            }

            var menus = new[]
            {
                new Menu { Code = "Sales", Title = "Sales", Controller = "Sales", Action = "Index", SortOrder = 1 },
                new Menu { Code = "SalesHistory", Title = "Sales History", Controller = "SalesHistory", Action = "Index", SortOrder = 2 },
                new Menu { Code = "Medicines", Title = "Medicines", Controller = "Medicines", Action = "Index", SortOrder = 3 },
                new Menu { Code = "StockBatches", Title = "Stock Batches", Controller = "StockBatches", Action = "Index", SortOrder = 4 },
                new Menu { Code = "StockHistory", Title = "Stock History", Controller = "StockHistory", Action = "Index", SortOrder = 5 },
                new Menu { Code = "Categories", Title = "Categories", Controller = "Categories", Action = "Index", SortOrder = 6 },
                new Menu { Code = "MedicineTypes", Title = "Medicine Types", Controller = "MedicineTypes", Action = "Index", SortOrder = 7 },
                new Menu { Code = "Units", Title = "Units", Controller = "Units", Action = "Index", SortOrder = 8 },
                new Menu { Code = "Generics", Title = "Generics", Controller = "Generics", Action = "Index", SortOrder = 9 },
                new Menu { Code = "Manufacturers", Title = "Manufacturers", Controller = "Manufacturers", Action = "Index", SortOrder = 10 },
                new Menu { Code = "PaymentMethods", Title = "Payment Methods", Controller = "PaymentMethods", Action = "Index", SortOrder = 11 },
                new Menu { Code = "Settings", Title = "Settings", Controller = "Settings", Action = "Index", SortOrder = 12 },
                new Menu { Code = "Roles", Title = "Roles", Controller = "Roles", Action = "Index", SortOrder = 13 },
                new Menu { Code = "Users", Title = "Users", Controller = "Users", Action = "Index", SortOrder = 14 },
                new Menu { Code = "Permissions", Title = "Permissions", Controller = "Permissions", Action = "Index", SortOrder = 15 },
                new Menu { Code = "AiAssistant", Title = "AI Copilot", Controller = "AiAssistant", Action = "Index", SortOrder = 16 },
                new Menu { Code = "Barcodes", Title = "Barcode Print", Controller = "Barcodes", Action = "Index", SortOrder = 17 }
            };

            var createdMenuCodes = new List<string>();

            foreach (var menu in menus)
            {
                var existing = await db.Menus.FirstOrDefaultAsync(m => m.Code == menu.Code);

                if (existing == null)
                {
                    db.Menus.Add(menu);
                    createdMenuCodes.Add(menu.Code);
                }
                else
                {
                    existing.Title = menu.Title;
                    existing.Controller = menu.Controller;
                    existing.Action = menu.Action;
                    existing.SortOrder = menu.SortOrder;
                }
            }
            await db.SaveChangesAsync();

            if (!await db.Companies.AnyAsync())
            {
                db.Companies.Add(new Company
                {
                    Name = "PharmaNova Pharmacy",
                    Address = "Chattogram, Bangladesh",
                    Phone = "01700000000",
                    Email = "info@pharmanova.com"
                });
                await db.SaveChangesAsync();
            }

            if (!await db.ShopSettings.AnyAsync())
            {
                var company = await db.Companies.FirstAsync();

                db.ShopSettings.Add(new ShopSetting
                {
                    ShopName = company.Name,
                    Address = company.Address,
                    Phone = company.Phone,
                    Email = company.Email,
                    InvoiceFooter = "Thank you for your purchase"
                });
                await db.SaveChangesAsync();
            }

            if (!await db.Categories.AnyAsync())
            {
                var names = new[]
                {
                    "Antibiotic",
                    "Pain Relief",
                    "Antacid",
                    "Cold and Flu",
                    "Vitamin and Supplement",
                    "Skin Care",
                    "Baby Care",
                    "Medical Device"
                };

                foreach (var name in names)
                    db.Categories.Add(new Category { Name = name, CreatedBy = "system" });

                await db.SaveChangesAsync();
            }

            await SeedListAsync<MedicineType>(db,
                "Tablet", "Capsule", "Syrup", "Suspension", "Injection",
                "Cream", "Ointment", "Drops", "Inhaler", "Powder");

            await SeedListAsync<Unit>(db,
                "Strip", "Piece", "Bottle", "Box", "Tube", "Vial", "Sachet", "Pack");

            await SeedListAsync<Generic>(db,
                "Paracetamol", "Amoxicillin", "Omeprazole", "Cetirizine", "Ibuprofen");

            await SeedListAsync<PaymentMethod>(db, "Cash", "bKash", "Nagad", "Card", "SSLCommerz");
            await EnsureNamesAsync<PaymentMethod>(db, new[] { "SSLCommerz" });

            if (!await db.UserInfos.AnyAsync())
            {
                var company = await db.Companies.FirstAsync();
                var cashierRole = await db.UserRoles.FirstOrDefaultAsync(r => r.RoleName == "Cashier");
                var hasher = new PasswordHasher<UserInfo>();

                var admin = new UserInfo
                {
                    FullName = "System Admin",
                    Username = "admin",
                    CompanyId = company.Id,
                    UserRoleId = adminRole.Id
                };
                admin.PasswordHash = hasher.HashPassword(admin, "Admin@123");
                db.UserInfos.Add(admin);

                if (cashierRole != null)
                {
                    var cashier = new UserInfo
                    {
                        FullName = "Test Cashier",
                        Username = "cashier",
                        CompanyId = company.Id,
                        UserRoleId = cashierRole.Id
                    };
                    cashier.PasswordHash = hasher.HashPassword(cashier, "Cashier@123");
                    db.UserInfos.Add(cashier);
                }

                await db.SaveChangesAsync();
            }

            await GrantCashierDefaultsAsync(db, createdMenuCodes);
            await SeedSampleMedicinesAsync(db);
            await BackfillOpeningMovementsAsync(db);
        }

        private static async Task SeedListAsync<T>(ApplicationDbContext db, params string[] names)
            where T : LookupBase, new()
        {
            var set = db.Set<T>();

            if (await set.AnyAsync())
                return;

            foreach (var name in names)
                set.Add(new T { Name = name, CreatedBy = "system" });

            await db.SaveChangesAsync();
        }

        private static async Task EnsureNamesAsync<T>(ApplicationDbContext db, IEnumerable<string?> names)
            where T : LookupBase, new()
        {
            var set = db.Set<T>();
            var existing = await set.Select(x => x.Name).ToListAsync();
            var known = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

            foreach (var name in names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (known.Add(name))
                    set.Add(new T { Name = name, CreatedBy = "system" });
            }

            await db.SaveChangesAsync();
        }

        private static async Task GrantCashierDefaultsAsync(ApplicationDbContext db, List<string> createdMenuCodes)
        {
            var cashier = await db.UserRoles.FirstOrDefaultAsync(r => r.RoleName == "Cashier");
            if (cashier == null)
                return;

            if (createdMenuCodes.Contains("Sales"))
            {
                var salesMenu = await db.Menus.FirstOrDefaultAsync(m => m.Code == "Sales");
                if (salesMenu != null && !await db.RolePermissions.AnyAsync(p => p.UserRoleId == cashier.Id && p.MenuId == salesMenu.Id))
                {
                    db.RolePermissions.Add(new RolePermission
                    {
                        UserRoleId = cashier.Id,
                        MenuId = salesMenu.Id,
                        CanView = true,
                        CanAdd = true
                    });
                }
            }

            if (createdMenuCodes.Contains("AiAssistant"))
            {
                var aiMenu = await db.Menus.FirstOrDefaultAsync(m => m.Code == "AiAssistant");
                if (aiMenu != null && !await db.RolePermissions.AnyAsync(p => p.UserRoleId == cashier.Id && p.MenuId == aiMenu.Id))
                {
                    db.RolePermissions.Add(new RolePermission
                    {
                        UserRoleId = cashier.Id,
                        MenuId = aiMenu.Id,
                        CanView = true
                    });
                }
            }

            await db.SaveChangesAsync();
        }

        private static async Task BackfillOpeningMovementsAsync(ApplicationDbContext db)
        {
            var batches = await db.StockBatches
                .AsNoTracking()
                .Where(b => !db.StockMovements.Any(m => m.StockBatchId == b.Id))
                .ToListAsync();

            if (batches.Count == 0)
                return;

            foreach (var batch in batches)
            {
                db.StockMovements.Add(new StockMovement
                {
                    MedicineId = batch.MedicineId,
                    StockBatchId = batch.Id,
                    MovementType = StockMovementTypes.Opening,
                    QuantityChange = batch.InitialQuantity,
                    BalanceAfter = batch.InitialQuantity,
                    Reference = batch.BatchNumber,
                    CreatedAt = batch.CreatedAt,
                    CreatedBy = batch.CreatedBy
                });
            }

            await db.SaveChangesAsync();
        }

        private sealed record Sample(
            string Name,
            string? Strength,
            string? Generic,
            string? Maker,
            string Category,
            string Type,
            string Unit,
            decimal Price,
            decimal Cost,
            (int Qty, int Days)[] Batches);

        private static async Task SeedSampleMedicinesAsync(ApplicationDbContext db)
        {
            if (await db.Medicines.AnyAsync())
                return;

            var categories = await db.Categories.ToDictionaryAsync(c => c.Name, c => c.Id, StringComparer.OrdinalIgnoreCase);
            if (categories.Count == 0)
                return;

            const string beximco = "Beximco Pharmaceuticals";
            const string square = "Square Pharmaceuticals";

            var samples = new[]
            {
                new Sample("Napa", "500 mg", "Paracetamol", beximco, "Pain Relief", "Tablet", "Strip", 12m, 9.5m, new[] { (240, 420), (120, 700) }),
                new Sample("Napa Extend", "665 mg", "Paracetamol", beximco, "Pain Relief", "Tablet", "Strip", 18m, 14m, new[] { (150, 380) }),
                new Sample("Ace", "500 mg", "Paracetamol", square, "Pain Relief", "Tablet", "Strip", 12m, 9.5m, new[] { (200, 300), (80, 540) }),
                new Sample("Seclo", "20 mg", "Omeprazole", square, "Antacid", "Capsule", "Strip", 42m, 33m, new[] { (90, 260) }),
                new Sample("Losectil", "20 mg", "Omeprazole", null, "Antacid", "Capsule", "Strip", 40m, 31m, new[] { (6, 180) }),
                new Sample("Fexo", "120 mg", "Fexofenadine", square, "Cold and Flu", "Tablet", "Strip", 60m, 47m, new[] { (45, 35) }),
                new Sample("Histacin", null, null, null, "Cold and Flu", "Tablet", "Strip", 20m, 15m, new[] { (70, 330) }),
                new Sample("Cetirizine", "10 mg", "Cetirizine", null, "Cold and Flu", "Tablet", "Strip", 25m, 18m, Array.Empty<(int, int)>()),
                new Sample("Amoxicillin", "500 mg", "Amoxicillin", null, "Antibiotic", "Capsule", "Strip", 95m, 74m, new[] { (60, 250) }),
                new Sample("Azithromycin", "500 mg", "Azithromycin", null, "Antibiotic", "Tablet", "Strip", 180m, 142m, new[] { (30, -15), (40, 400) }),
                new Sample("Cefixime", "200 mg", "Cefixime", null, "Antibiotic", "Capsule", "Strip", 160m, 125m, new[] { (25, 310) }),
                new Sample("Ibuprofen", "400 mg", "Ibuprofen", null, "Pain Relief", "Tablet", "Strip", 25m, 19m, new[] { (110, 365) }),
                new Sample("Paracetamol Syrup", "60 ml", "Paracetamol", null, "Pain Relief", "Syrup", "Bottle", 40m, 30m, new[] { (75, 390) }),
                new Sample("Oral Rehydration Salt", null, null, null, "Vitamin and Supplement", "Powder", "Sachet", 7m, 5m, new[] { (400, 500) }),
                new Sample("Vitamin C", "500 mg", "Ascorbic Acid", null, "Vitamin and Supplement", "Tablet", "Strip", 35m, 26m, new[] { (15, 60) }),
                new Sample("Calcium with Vitamin D3", null, "Calcium", null, "Vitamin and Supplement", "Tablet", "Strip", 120m, 95m, new[] { (55, 420) }),
                new Sample("Multivitamin", null, null, null, "Vitamin and Supplement", "Capsule", "Strip", 150m, 118m, new[] { (8, 275) }),
                new Sample("Zinc", "20 mg", "Zinc Sulphate", null, "Vitamin and Supplement", "Tablet", "Strip", 40m, 30m, new[] { (65, 330) }),
                new Sample("Salbutamol Inhaler", "100 mcg", "Salbutamol", null, "Cold and Flu", "Inhaler", "Piece", 280m, 225m, new[] { (18, 480) }),
                new Sample("Cough Syrup", "100 ml", null, null, "Cold and Flu", "Syrup", "Bottle", 85m, 65m, new[] { (40, 300), (35, 520) }),
                new Sample("Antiseptic Cream", "15 g", null, null, "Skin Care", "Cream", "Tube", 70m, 52m, new[] { (30, 450) }),
                new Sample("Hydrocortisone Cream", "15 g", "Hydrocortisone", null, "Skin Care", "Cream", "Tube", 90m, 70m, new[] { (20, 28) }),
                new Sample("Baby Powder", "100 g", null, null, "Baby Care", "Powder", "Bottle", 180m, 140m, new[] { (25, 600) }),
                new Sample("Digital Thermometer", null, null, null, "Medical Device", "Device", "Piece", 350m, 270m, new[] { (12, 900) }),
                new Sample("Surgical Mask", "50 pcs", null, null, "Medical Device", "Device", "Box", 150m, 110m, new[] { (35, 720) })
            };

            await EnsureNamesAsync<Generic>(db, samples.Select(x => x.Generic));
            await EnsureNamesAsync<Manufacturer>(db, samples.Select(x => x.Maker));
            await EnsureNamesAsync<MedicineType>(db, samples.Select(x => x.Type));
            await EnsureNamesAsync<Unit>(db, samples.Select(x => x.Unit));

            var generics = await db.Generics.ToDictionaryAsync(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
            var makers = await db.Manufacturers.ToDictionaryAsync(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
            var types = await db.MedicineTypes.ToDictionaryAsync(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);
            var units = await db.Units.ToDictionaryAsync(x => x.Name, x => x.Id, StringComparer.OrdinalIgnoreCase);

            var today = DateOnly.FromDateTime(DateTime.Now);

            for (var i = 0; i < samples.Length; i++)
            {
                var sample = samples[i];

                var medicine = new Medicine
                {
                    Name = sample.Name,
                    Strength = sample.Strength,
                    SellingPrice = sample.Price,
                    CategoryId = categories.TryGetValue(sample.Category, out var categoryId) ? categoryId : categories.Values.First(),
                    MedicineTypeId = types[sample.Type],
                    UnitId = units[sample.Unit],
                    GenericId = sample.Generic != null && generics.TryGetValue(sample.Generic, out var genericId) ? genericId : null,
                    ManufacturerId = sample.Maker != null && makers.TryGetValue(sample.Maker, out var makerId) ? makerId : null,
                    CreatedBy = "system"
                };

                for (var n = 0; n < sample.Batches.Length; n++)
                {
                    var batch = sample.Batches[n];

                    medicine.Batches.Add(new StockBatch
                    {
                        BatchNumber = "B" + (i + 1).ToString("000") + (char)('A' + n),
                        ExpiryDate = today.AddDays(batch.Days),
                        PurchasePrice = sample.Cost,
                        InitialQuantity = batch.Qty,
                        Quantity = batch.Qty,
                        Source = "Opening",
                        CreatedBy = "system"
                    });
                }

                db.Medicines.Add(medicine);
            }

            await db.SaveChangesAsync();
        }
    }
}