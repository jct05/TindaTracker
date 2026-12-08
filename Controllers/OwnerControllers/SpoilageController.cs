using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class SpoilageController : OwnerBase
    {
        public SpoilageController(AppDbContext db) : base(db) { }

        private decimal GetUnitCost(int productID)
        {
            var delivery = _db.DeliveryProducts.Include(d => d.Delivery).Where(d => d.ProductID == productID).OrderByDescending(d => d.Delivery!.DeliveryDate).ThenByDescending(d => d.DeliveryProductID).FirstOrDefault();
            var trip = _db.TripProducts.Include(t => t.Trip).Where(t => t.ProductID == productID).OrderByDescending(t => t.Trip!.TripDate).ThenByDescending(t => t.TripProductID).FirstOrDefault();

            if (delivery == null && trip == null) return _db.Products.Where(p => p.ProductID == productID).Select(p => p.UnitCost).FirstOrDefault();
            if (trip == null) return delivery!.UnitCost;
            if (delivery == null) return trip.UnitCost;
            if (delivery.Delivery!.DeliveryDate >= trip.Trip!.TripDate) return delivery.UnitCost;
            return trip.UnitCost;
        }

        public IActionResult Index()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var records = _db.SpoilageRecords.Include(s => s.Product).Where(s => s.UserID == CurrentUserID()).OrderByDescending(s => s.DateDiscarded).ToList();

            decimal totalLoss = 0;
            foreach (var record in records)
            {
                totalLoss += record.Quantity * record.UnitCost;
            }
            ViewBag.TotalLoss = totalLoss;

            return View("~/Views/Owner/Spoilage/Index.cshtml", records);
        }

        [HttpGet]
        public IActionResult Create(int productID = 0)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var products = _db.Products.Where(p => p.UserID == CurrentUserID() && p.IsPerishable).OrderBy(p => p.Name).ToList();
            if (products.Count == 0)
            {
                SetError("Mark a product as perishable first before recording spoilage.");
                return RedirectToAction("Index");
            }

            var product = products.FirstOrDefault(p => p.ProductID == productID);
            if (product == null) product = products[0];

            ViewBag.Products = products;
            ViewBag.Category = product.Category;
            ViewBag.Unit = product.UnitType;
            ViewBag.UnitCost = GetUnitCost(product.ProductID);
            ViewBag.Available = GetStock(product.ProductID);
            return View("~/Views/Owner/Spoilage/Form.cshtml", new SpoilageRecord { ProductID = product.ProductID });
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var record = _db.SpoilageRecords.Include(s => s.Product).FirstOrDefault(s => s.SpoilageID == id && s.UserID == CurrentUserID());
            if (record == null) return RedirectToAction("Index");

            ViewBag.ProductName = record.Product != null ? record.Product.Name : "";
            ViewBag.Category = record.Product != null ? record.Product.Category : "";
            ViewBag.Unit = record.UnitType;
            ViewBag.UnitCost = record.UnitCost;
            ViewBag.Available = GetStock(record.ProductID) + record.Quantity;
            return View("~/Views/Owner/Spoilage/Form.cshtml", record);
        }

        [HttpPost]
        public IActionResult Save(int id, int productID, DateTime dateDiscarded, int quantity, string reason)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            SpoilageRecord? record = null;
            if (id != 0)
            {
                record = _db.SpoilageRecords.FirstOrDefault(s => s.SpoilageID == id && s.UserID == CurrentUserID());
                if (record == null) return RedirectToAction("Index");
                productID = record.ProductID;
            }

            var product = _db.Products.FirstOrDefault(p => p.ProductID == productID && p.UserID == CurrentUserID());
            if (product == null) return RedirectToAction("Index");

            if (!product.IsPerishable)
            {
                SetError("Only perishable products can be recorded as spoiled.");
                return RedirectToAction("Index");
            }

            int available = GetStock(productID);
            if (record != null) available += record.Quantity;

            if (dateDiscarded.Date < DateTime.Today)
            {
                SetError("Date cannot be earlier than today.");
                if (id == 0) return RedirectToAction("Create", new { productID = productID });
                return RedirectToAction("Edit", new { id = id });
            }

            if (quantity < 1)
            {
                SetError("Quantity must be at least 1.");
                if (id == 0) return RedirectToAction("Create", new { productID = productID });
                return RedirectToAction("Edit", new { id = id });
            }

            if (quantity > available)
            {
                SetError("Quantity is more than the stock available (" + available + ").");
                if (id == 0) return RedirectToAction("Create", new { productID = productID });
                return RedirectToAction("Edit", new { id = id });
            }

            if (record == null)
            {
                decimal unitCost = GetUnitCost(productID);
                if (unitCost <= 0)
                {
                    SetError("This product has no cost yet. Set a unit cost on the Products page or add it to a delivery or restocking trip first.");
                    return RedirectToAction("Create", new { productID = productID });
                }

                record = new SpoilageRecord();
                record.UserID = CurrentUserID();
                record.ProductID = productID;
                record.UnitType = product.UnitType;
                record.UnitCost = unitCost;
                _db.SpoilageRecords.Add(record);
            }

            record.DateDiscarded = dateDiscarded;
            record.Quantity = quantity;
            record.Reason = reason;
            _db.SaveChanges();

            Log(id == 0 ? "Added Spoilage" : "Edited Spoilage", "Spoilage record for product #" + productID);
            TempData["Success"] = "Spoilage record saved.";
            return RedirectToAction("Index");
        }

        public IActionResult ConfirmDelete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var record = _db.SpoilageRecords.Include(s => s.Product).FirstOrDefault(s => s.SpoilageID == id && s.UserID == CurrentUserID());
            if (record == null) return RedirectToAction("Index");

            ViewBag.Title = "Delete Spoilage Record";
            ViewBag.Message = "Are you sure you want to delete this spoilage record?";
            ViewBag.Details = new List<string>
            {
                "Date: " + record.DateDiscarded.ToString("MMM dd, yyyy"),
                "Product: " + (record.Product != null ? record.Product.Name : ""),
                "Unit: " + record.UnitType,
                "Quantity: " + record.Quantity,
                "Loss: ₱" + (record.Quantity * record.UnitCost).ToString("N2"),
                "Reason: " + record.Reason
            };
            ViewBag.PostUrl = "/Spoilage/Delete/" + id;
            ViewBag.CancelUrl = "/Spoilage/Index";
            ViewBag.ButtonText = "Delete";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var record = _db.SpoilageRecords.FirstOrDefault(s => s.SpoilageID == id && s.UserID == CurrentUserID());
            if (record == null) return RedirectToAction("Index");

            record.Status = RecordStatus.Hidden; // soft delete
            _db.SaveChanges();

            Log("Deleted Spoilage", "Spoilage record #" + id);
            TempData["Success"] = "Spoilage record deleted.";
            return RedirectToAction("Index");
        }
    }
}