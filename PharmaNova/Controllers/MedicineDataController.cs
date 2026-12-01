using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaNova.Data;
using PharmaNova.Security;
using PharmaNova.Services;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class MedicineDataController : DataControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IPermissionService _permissions;

        public MedicineDataController(
            ApplicationDbContext db,
            IExportService export,
            ISettingService settings,
            IPermissionService permissions) : base(export, settings)
        {
            _db = db;
            _permissions = permissions;
        }

        [HttpGet]
        [HasPermission("Medicines", "View")]
        public async Task<IActionResult> Medicines(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
        {
            var query = await MedicinesQueryAsync(search, sortField, sortDir);
            return await PageResult(query, page, size);
        }

        [HttpGet]
        [HasPermission("Medicines", "View")]
        public async Task<IActionResult> ExportMedicines(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
        {
            var query = await MedicinesQueryAsync(search, sortField, sortDir);
            var rows = await query.Take(ExportLimit).ToListAsync();

            var table = await NewTableAsync(
                "Medicines",
                new[] { "#", "Medicine", "Strength", "Generic", "Manufacturer", "Category", "Type", "Unit", "Selling Price", "Stock", "Status" },
                search,
                tz);

            var number = 0;
            foreach (var r in rows)
            {
                table.Rows.Add(new[]
                {
                    (++number).ToString(), r.Name, Dash(r.Strength), Dash(r.GenericName), Dash(r.ManufacturerName),
                    r.CategoryName, r.TypeName, r.UnitName, Money(r.SellingPrice), r.Stock.ToString(), StatusText(r.IsActive)
                });
            }

            return BuildFile(table, format, tz);
        }

        [HttpGet]
        [HasPermission("StockBatches", "View")]
        public async Task<IActionResult> StockBatches(int page = 1, int size = 10, string? search = null, string? sortField = null, string? sortDir = null)
        {
            var query = await StockQueryAsync(search, sortField, sortDir);
            return await PageResult(query, page, size);
        }

        [HttpGet]
        [HasPermission("StockBatches", "View")]
        public async Task<IActionResult> ExportStockBatches(string format = "xlsx", string? search = null, string? sortField = null, string? sortDir = null, int tz = 0)
        {
            var query = await StockQueryAsync(search, sortField, sortDir);
            var rows = await query.Take(ExportLimit).ToListAsync();

            var table = await NewTableAsync(
                "Stock Batches",
                new[] { "#", "Medicine", "Batch No", "Expiry Date", "Quantity", "Purchase Price", "Status" },
                search,
                tz);

            var number = 0;
            foreach (var r in rows)
            {
                var name = string.IsNullOrWhiteSpace(r.Strength) ? r.MedicineName : r.MedicineName + " " + r.Strength;
                table.Rows.Add(new[]
                {
                    (++number).ToString(), name, r.BatchNumber,
                    r.ExpiryDate.ToString("dd MMM yyyy", System.Globalization.CultureInfo.InvariantCulture),
                    r.Quantity.ToString(), Money(r.PurchasePrice), StockStatusText(r)
                });
            }

            return BuildFile(table, format, tz);
        }

        [HttpGet]
        public async Task<IActionResult> Lookup(string? term = null)
        {
            var allowed = await _permissions.HasAsync("StockBatches", "Add")
                || await _permissions.HasAsync("Medicines", "View")
                || await _permissions.HasAsync("Sales", "Add");

            if (!allowed)
                return StatusCode(StatusCodes.Status403Forbidden);

            var text = (term ?? string.Empty).Trim().ToLower();
            var today = DateOnly.FromDateTime(DateTime.Now);

            var query = _db.Medicines
                .AsNoTracking()
                .Where(m => m.IsActive);

            if (text.Length > 0)
            {
                query = query.Where(m =>
                    m.Name.ToLower().Contains(text) ||
                    (m.Strength != null && m.Strength.ToLower().Contains(text)) ||
                    (m.Barcode != null && m.Barcode.ToLower().Contains(text)) ||
                    (m.Generic != null && m.Generic.Name.ToLower().Contains(text)));
            }

            var rows = await query
                .OrderBy(m => m.Name)
                .ThenBy(m => m.Strength)
                .Take(50)
                .Select(m => new
                {
                    id = m.Id,
                    name = m.Name,
                    strength = m.Strength,
                    typeName = m.MedicineType != null ? m.MedicineType.Name : string.Empty,
                    genericName = m.Generic != null ? m.Generic.Name : null,
                    price = m.SellingPrice,
                    stock = m.Batches.Where(b => b.ExpiryDate >= today).Sum(b => b.Quantity)
                })
                .ToListAsync();

            return Json(rows);
        }

        private async Task<IQueryable<GridMedicineRow>> MedicinesQueryAsync(string? search, string? sortField, string? sortDir)
        {
            var shop = await Settings.GetAsync();
            var limit = shop.LowStockLimit;
            var today = DateOnly.FromDateTime(DateTime.Now);

            var query = _db.Medicines.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(m =>
                    m.Name.ToLower().Contains(term) ||
                    (m.Barcode != null && m.Barcode.ToLower().Contains(term)) ||
                    (m.Generic != null && m.Generic.Name.ToLower().Contains(term)) ||
                    (m.Manufacturer != null && m.Manufacturer.Name.ToLower().Contains(term)));
            }

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "genericName" => Order(query, m => m.Generic != null ? m.Generic.Name : null, desc, m => m.Id),
                "categoryName" => Order(query, m => m.Category!.Name, desc, m => m.Id),
                "typeName" => Order(query, m => m.MedicineType!.Name, desc, m => m.Id),
                "unitName" => Order(query, m => m.Unit!.Name, desc, m => m.Id),
                "sellingPrice" => Order(query, m => m.SellingPrice, desc, m => m.Id),
                "stock" => Order(query, m => m.Batches.Where(b => b.ExpiryDate >= today).Sum(b => b.Quantity), desc, m => m.Id),
                "isActive" => Order(query, m => m.IsActive, desc, m => m.Id),
                _ => Order(query, m => m.Name, desc, m => m.Id)
            };

            return query.Select(m => new GridMedicineRow
            {
                Id = m.Id,
                Name = m.Name,
                Strength = m.Strength,
                Barcode = m.Barcode,
                GenericName = m.Generic != null ? m.Generic.Name : null,
                ManufacturerName = m.Manufacturer != null ? m.Manufacturer.Name : null,
                CategoryName = m.Category != null ? m.Category.Name : string.Empty,
                TypeName = m.MedicineType != null ? m.MedicineType.Name : string.Empty,
                UnitName = m.Unit != null ? m.Unit.Name : string.Empty,
                SellingPrice = m.SellingPrice,
                Stock = m.Batches.Where(b => b.ExpiryDate >= today).Sum(b => b.Quantity),
                LowStockLimit = limit,
                IsActive = m.IsActive
            });
        }

        private async Task<IQueryable<GridStockRow>> StockQueryAsync(string? search, string? sortField, string? sortDir)
        {
            var shop = await Settings.GetAsync();
            var days = shop.ExpiryAlertDays;
            var today = DateOnly.FromDateTime(DateTime.Now);

            var query = _db.StockBatches.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(b =>
                    b.BatchNumber.ToLower().Contains(term) ||
                    b.Medicine!.Name.ToLower().Contains(term));
            }

            var desc = IsDesc(sortDir);
            query = sortField switch
            {
                "medicineName" => Order(query, b => b.Medicine!.Name, desc, b => b.Id),
                "batchNumber" => Order(query, b => b.BatchNumber, desc, b => b.Id),
                "quantity" => Order(query, b => b.Quantity, desc, b => b.Id),
                "purchasePrice" => Order(query, b => b.PurchasePrice, desc, b => b.Id),
                _ => Order(query, b => b.ExpiryDate, desc, b => b.Id)
            };

            return query.Select(b => new GridStockRow
            {
                Id = b.Id,
                MedicineName = b.Medicine!.Name,
                Strength = b.Medicine.Strength,
                BatchNumber = b.BatchNumber,
                ExpiryDate = b.ExpiryDate,
                Quantity = b.Quantity,
                InitialQuantity = b.InitialQuantity,
                PurchasePrice = b.PurchasePrice,
                Source = b.Source,
                Today = today,
                AlertDays = days
            });
        }

        private static string StockStatusText(GridStockRow row)
        {
            return row.Status switch
            {
                "empty" => "Empty",
                "expired" => "Expired",
                "expiring" => row.DaysLeft == 0 ? "Expires today" : "Expires in " + row.DaysLeft + " days",
                _ => "OK"
            };
        }
    }
}