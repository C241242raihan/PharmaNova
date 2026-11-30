using Microsoft.AspNetCore.Mvc;
using PharmaNova.Data;
using PharmaNova.Models;
using PharmaNova.Security;
using PharmaNova.ViewModels;

namespace PharmaNova.Controllers
{
    public class PaymentMethodsController : LookupControllerBase<PaymentMethod>
    {
        public PaymentMethodsController(ApplicationDbContext db) : base(db) { }

        protected override string MenuCode => "PaymentMethods";
        protected override string Plural => "Payment Methods";
        protected override string Singular => "Payment method";
        protected override string Subtitle => "Ways customers can pay, such as cash or mobile banking";

        [HasPermission("PaymentMethods", "View")]
        public Task<IActionResult> Index(string? search, int page = 1) => IndexCore(search, page);

        [HttpGet]
        [HasPermission("PaymentMethods", "View")]
        public Task<IActionResult> GridData([FromQuery] GridRequest request) => GridDataCore(request);

        [HttpGet]
        [HasPermission("PaymentMethods", "Add")]
        public IActionResult Create() => CreateGetCore();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("PaymentMethods", "Add")]
        public Task<IActionResult> Create(LookupFormViewModel model) => CreatePostCore(model);

        [HttpGet]
        [HasPermission("PaymentMethods", "Edit")]
        public Task<IActionResult> Edit(int id) => EditGetCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("PaymentMethods", "Edit")]
        public Task<IActionResult> Edit(LookupFormViewModel model) => EditPostCore(model);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("PaymentMethods", "Edit")]
        public Task<IActionResult> Toggle(int id) => ToggleCore(id);

        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("PaymentMethods", "Delete")]
        public Task<IActionResult> Delete(int id) => DeleteCore(id);
    }
}