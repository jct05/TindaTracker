using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class ProductController : OwnerBase
    {
        public ProductController(AppDbContext db) : base(db) { }

        public IActionResult Index()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var products = _db.Products.Include(p => p.Supplier).Where(p => p.UserID == CurrentUserID()).OrderBy(p => p.Name).ToList();

            var stock = new Dictionary<int, int>();
            foreach (var p in products)
            {
                stock[p.ProductID] = GetStock(p.ProductID);
            }
            ViewBag.Stock = stock;

            return View("~/Views/Owner/Product/Index.cshtml", products);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            ViewBag.Suppliers = _db.Suppliers.Where(s => s.UserID == CurrentUserID()).OrderBy(s => s.Name).ToList();
            return View("~/Views/Owner/Product/Form.cshtml", new Product { UnitType = "" });
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var product = _db.Products.FirstOrDefault(p => p.ProductID == id && p.UserID == CurrentUserID());
            if (product == null) return RedirectToAction("Index");

            ViewBag.Stock = GetStock(id);

            ViewBag.Suppliers = _db.Suppliers.Where(s => s.UserID == CurrentUserID()).OrderBy(s => s.Name).ToList();
            return View("~/Views/Owner/Product/Form.cshtml", product);
        }

        [HttpPost]
        public IActionResult Save(int id, int? supplierID, string name, string unitType, string category, bool isPerishable, int quantity, decimal unitCost)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            if (quantity < 0 || unitCost < 0)
            {
                SetError("Quantity and unit cost cannot be negative.");
                if (id == 0) return RedirectToAction("Create");
                return RedirectToAction("Edit", new { id = id });
            }

            Product? product;
            if (id == 0)
            {
                product = new Product();
                product.UserID = CurrentUserID();
                _db.Products.Add(product);
            }
            else
            {
                product = _db.Products.FirstOrDefault(p => p.ProductID == id && p.UserID == CurrentUserID());
                if (product == null) return RedirectToAction("Index");
            }

            product.SupplierID = supplierID;
            product.Name = name;
            product.UnitType = unitType;
            product.Category = category;
            product.IsPerishable = isPerishable;
            product.Quantity = quantity - (GetStock(id) - product.Quantity);
            product.UnitCost = unitCost;
            _db.SaveChanges();

            Log(id == 0 ? "Added Product" : "Edited Product", "Product: " + name);
            TempData["Success"] = "Product saved.";
            return RedirectToAction("Index");
        }

        public IActionResult ConfirmDelete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var product = _db.Products.Include(p => p.Supplier).FirstOrDefault(p => p.ProductID == id && p.UserID == CurrentUserID());
            if (product == null) return RedirectToAction("Index");

            ViewBag.Title = "Delete Product";
            ViewBag.Message = "Are you sure you want to delete this product? Its trip items, delivery items and spoilage records will be deleted too.";
            ViewBag.Details = new List<string>
            {
                "Name: " + product.Name,
                "Unit: " + product.UnitType,
                "Category: " + product.Category,
                "Supplier: " + (product.Supplier != null ? product.Supplier.Name : "None"),
                "Perishable: " + (product.IsPerishable ? "Yes" : "No"),
                "Quantity: " + GetStock(id)
            };
            ViewBag.PostUrl = "/Product/Delete/" + id;
            ViewBag.CancelUrl = "/Product/Index";
            ViewBag.ButtonText = "Delete";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var product = _db.Products.FirstOrDefault(p => p.ProductID == id && p.UserID == CurrentUserID());
            if (product == null) return RedirectToAction("Index");

            // soft delete: mark as deleted instead of removing the rows
            foreach (var item in _db.TripProducts.Where(t => t.ProductID == id).ToList())
            {
                item.Status = RecordStatus.Hidden;
            }
            foreach (var item in _db.DeliveryProducts.Where(d => d.ProductID == id).ToList())
            {
                item.Status = RecordStatus.Hidden;
            }
            foreach (var record in _db.SpoilageRecords.Where(r => r.ProductID == id).ToList())
            {
                record.Status = RecordStatus.Hidden;
            }
            product.Status = RecordStatus.Hidden;
            _db.SaveChanges();

            Log("Deleted Product", "Product: " + product.Name);
            TempData["Success"] = "Product deleted.";
            return RedirectToAction("Index");
        }
    }
}