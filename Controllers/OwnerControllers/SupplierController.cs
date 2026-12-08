using Microsoft.AspNetCore.Mvc;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class SupplierController : OwnerBase
    {
        public SupplierController(AppDbContext db) : base(db) { }

        public IActionResult Index()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            return View("~/Views/Owner/Supplier/Index.cshtml", _db.Suppliers.Where(s => s.UserID == CurrentUserID()).OrderBy(s => s.Name).ToList());
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            return View("~/Views/Owner/Supplier/Form.cshtml", new Supplier());
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var supplier = _db.Suppliers.FirstOrDefault(s => s.SupplierID == id && s.UserID == CurrentUserID());
            if (supplier == null) return RedirectToAction("Index");

            return View("~/Views/Owner/Supplier/Form.cshtml", supplier);
        }

        [HttpPost]
        public IActionResult Save(int id, string name, string contactNumber, string notes)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            Supplier? supplier;
            if (id == 0)
            {
                supplier = new Supplier();
                supplier.UserID = CurrentUserID();
                _db.Suppliers.Add(supplier);
            }
            else
            {
                supplier = _db.Suppliers.FirstOrDefault(s => s.SupplierID == id && s.UserID == CurrentUserID());
                if (supplier == null) return RedirectToAction("Index");
            }

            supplier.Name = name;
            supplier.ContactNumber = contactNumber;
            supplier.Notes = notes;
            _db.SaveChanges();

            Log(id == 0 ? "Added Supplier" : "Edited Supplier", "Supplier: " + name);
            TempData["Success"] = "Supplier saved.";
            return RedirectToAction("Index");
        }

        public IActionResult ConfirmDelete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var supplier = _db.Suppliers.FirstOrDefault(s => s.SupplierID == id && s.UserID == CurrentUserID());
            if (supplier == null) return RedirectToAction("Index");

            ViewBag.Title = "Delete Supplier";
            ViewBag.Message = "Are you sure you want to delete this supplier?";
            ViewBag.Details = new List<string>
            {
                "Name: " + supplier.Name,
                "Contact Number: " + supplier.ContactNumber,
                "Notes: " + supplier.Notes
            };
            ViewBag.PostUrl = "/Supplier/Delete/" + id;
            ViewBag.CancelUrl = "/Supplier/Index";
            ViewBag.ButtonText = "Delete";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var supplier = _db.Suppliers.FirstOrDefault(s => s.SupplierID == id && s.UserID == CurrentUserID());
            if (supplier == null) return RedirectToAction("Index");

            if (_db.Products.Any(p => p.SupplierID == id) || _db.Deliveries.Any(d => d.SupplierID == id))
            {
                SetError("Cannot delete: this supplier still has products or deliveries.");
                return RedirectToAction("Index");
            }

            supplier.Status = RecordStatus.Hidden; // soft delete
            _db.SaveChanges();

            Log("Deleted Supplier", "Supplier: " + supplier.Name);
            TempData["Success"] = "Supplier deleted.";
            return RedirectToAction("Index");
        }
    }
}