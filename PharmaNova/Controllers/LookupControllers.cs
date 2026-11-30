
using Microsoft.AspNetCore.Mvc;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class MedicineTypesController : LookupControllerBase<MedicineType>
    {
        public MedicineTypesController(ApplicationDbContext db) : base(db) { }

        protected override string MenuCode => "MedicineTypes";
        protected override string Plural => "Medicine Types";
        protected override string Singular => "Medicine type";
        protected override string Subtitle => "Forms of medicine such as tablet or syrup";

        [HasPermission("MedicineTypes", "View")]
        public Task<IActionResult> Index(string? search, int page = 1) => IndexCore(search, page);

        [HttpGet]
        [HasPermission("MedicineTypes", "View")]
        public Task<IActionResult> GridData([FromQuery] GridRequest request) => GridDataCore(request);

        [HttpGet]
        [HasPermission("MedicineTypes", "Add")]
        public IActionResult Create() => CreateGetCore();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("MedicineTypes", "Add")]
        public Task<IActionResult> Create(LookupFormViewModel model) => CreatePostCore(model);

        [HttpGet]
        [HasPermission("MedicineTypes", "Edit")]
        public Task<IActionResult> Edit(int id) => EditGetCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("MedicineTypes", "Edit")]
        public Task<IActionResult> Edit(LookupFormViewModel model) => EditPostCore(model);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("MedicineTypes", "Edit")]
        public Task<IActionResult> Toggle(int id) => ToggleCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("MedicineTypes", "Delete")]
        public Task<IActionResult> Delete(int id) => DeleteCore(id);
    }

    public class UnitsController : LookupControllerBase<Unit>
    {
        public UnitsController(ApplicationDbContext db) : base(db) { }

        protected override string MenuCode => "Units";
        protected override string Plural => "Units";
        protected override string Singular => "Unit";
        protected override string Subtitle => "Selling units such as strip, piece or bottle";

        [HasPermission("Units", "View")]
        public Task<IActionResult> Index(string? search, int page = 1) => IndexCore(search, page);

        [HttpGet]
        [HasPermission("Units", "View")]
        public Task<IActionResult> GridData([FromQuery] GridRequest request) => GridDataCore(request);

        [HttpGet]
        [HasPermission("Units", "Add")]
        public IActionResult Create() => CreateGetCore();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Units", "Add")]
        public Task<IActionResult> Create(LookupFormViewModel model) => CreatePostCore(model);

        [HttpGet]
        [HasPermission("Units", "Edit")]
        public Task<IActionResult> Edit(int id) => EditGetCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Units", "Edit")]
        public Task<IActionResult> Edit(LookupFormViewModel model) => EditPostCore(model);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Units", "Edit")]
        public Task<IActionResult> Toggle(int id) => ToggleCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Units", "Delete")]
        public Task<IActionResult> Delete(int id) => DeleteCore(id);
    }

    public class GenericsController : LookupControllerBase<Generic>
    {
        public GenericsController(ApplicationDbContext db) : base(db) { }

        protected override string MenuCode => "Generics";
        protected override string Plural => "Generics";
        protected override string Singular => "Generic";
        protected override string Subtitle => "Generic names of medicines";

        [HasPermission("Generics", "View")]
        public Task<IActionResult> Index(string? search, int page = 1) => IndexCore(search, page);

        [HttpGet]
        [HasPermission("Generics", "View")]
        public Task<IActionResult> GridData([FromQuery] GridRequest request) => GridDataCore(request);

        [HttpGet]
        [HasPermission("Generics", "Add")]
        public IActionResult Create() => CreateGetCore();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Generics", "Add")]
        public Task<IActionResult> Create(LookupFormViewModel model) => CreatePostCore(model);

        [HttpGet]
        [HasPermission("Generics", "Edit")]
        public Task<IActionResult> Edit(int id) => EditGetCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Generics", "Edit")]
        public Task<IActionResult> Edit(LookupFormViewModel model) => EditPostCore(model);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Generics", "Edit")]
        public Task<IActionResult> Toggle(int id) => ToggleCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Generics", "Delete")]
        public Task<IActionResult> Delete(int id) => DeleteCore(id);
    }

    public class ManufacturersController : LookupControllerBase<Manufacturer>
    {
        public ManufacturersController(ApplicationDbContext db) : base(db) { }

        protected override string MenuCode => "Manufacturers";
        protected override string Plural => "Manufacturers";
        protected override string Singular => "Manufacturer";
        protected override string Subtitle => "Companies that make your medicines";

        [HasPermission("Manufacturers", "View")]
        public Task<IActionResult> Index(string? search, int page = 1) => IndexCore(search, page);

        [HttpGet]
        [HasPermission("Manufacturers", "View")]
        public Task<IActionResult> GridData([FromQuery] GridRequest request) => GridDataCore(request);

        [HttpGet]
        [HasPermission("Manufacturers", "Add")]
        public IActionResult Create() => CreateGetCore();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Manufacturers", "Add")]
        public Task<IActionResult> Create(LookupFormViewModel model) => CreatePostCore(model);

        [HttpGet]
        [HasPermission("Manufacturers", "Edit")]
        public Task<IActionResult> Edit(int id) => EditGetCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Manufacturers", "Edit")]
        public Task<IActionResult> Edit(LookupFormViewModel model) => EditPostCore(model);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Manufacturers", "Edit")]
        public Task<IActionResult> Toggle(int id) => ToggleCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("Manufacturers", "Delete")]
        public Task<IActionResult> Delete(int id) => DeleteCore(id);
    }
}
