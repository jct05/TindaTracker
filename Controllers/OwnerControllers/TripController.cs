using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class TripController : OwnerBase
    {
        public TripController(AppDbContext db) : base(db) { }

        public IActionResult Index()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var trips = _db.RestockingTrips.Where(t => t.UserID == CurrentUserID()).OrderByDescending(t => t.TripDate).ToList();

            var itemTotals = new Dictionary<int, decimal>();
            foreach (var trip in trips)
            {
                decimal total = 0;
                var items = _db.TripProducts.Where(i => i.TripID == trip.TripID).ToList();
                foreach (var item in items)
                {
                    total += item.Quantity * item.UnitCost;
                }
                itemTotals[trip.TripID] = total;
            }
            ViewBag.ItemTotals = itemTotals;

            return View("~/Views/Owner/Trip/Index.cshtml", trips);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            return View("~/Views/Owner/Trip/Form.cshtml", new RestockingTrip());
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var trip = _db.RestockingTrips.FirstOrDefault(t => t.TripID == id && t.UserID == CurrentUserID());
            if (trip == null) return RedirectToAction("Index");

            return View("~/Views/Owner/Trip/Form.cshtml", trip);
        }

        [HttpPost]
        public IActionResult Save(int id, DateTime tripDate, string destination, decimal travelCost, string note)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            RestockingTrip? trip;
            if (id == 0)
            {
                trip = new RestockingTrip();
                trip.UserID = CurrentUserID();
                _db.RestockingTrips.Add(trip);
            }
            else
            {
                trip = _db.RestockingTrips.FirstOrDefault(t => t.TripID == id && t.UserID == CurrentUserID());
                if (trip == null) return RedirectToAction("Index");
            }

            trip.TripDate = tripDate;
            trip.Destination = destination;
            trip.TravelCost = travelCost;
            trip.Note = note;
            _db.SaveChanges();

            Log(id == 0 ? "Added Trip" : "Edited Trip", "Trip to " + destination);

            if (id == 0) return RedirectToAction("Details", new { id = trip.TripID });
            return RedirectToAction("Index");
        }

        public IActionResult Details(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var trip = _db.RestockingTrips.FirstOrDefault(t => t.TripID == id && t.UserID == CurrentUserID());
            if (trip == null) return RedirectToAction("Index");

            var items = _db.TripProducts.Include(i => i.Product).Where(i => i.TripID == id).ToList();
            decimal total = 0;
            foreach (var item in items)
            {
                total += item.Quantity * item.UnitCost;
            }

            ViewBag.Items = items;
            ViewBag.ItemsTotal = total;
            ViewBag.Products = _db.Products.Where(p => p.UserID == CurrentUserID()).OrderBy(p => p.Name).ToList();
            return View("~/Views/Owner/Trip/Details.cshtml", trip);
        }

        [HttpPost]
        public IActionResult AddItem(int tripID, string productName, string category, string unitType, bool isPerishable, int quantity, decimal unitCost)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");
            if (!OwnsTrip(tripID)) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(productName) || productName.Trim().Length > 45)
            {
                SetError("Enter a product name (up to 45 characters).");
                return RedirectToAction("Details", new { id = tripID });
            }

            if (quantity < 1 || unitCost < 0)
            {
                SetError("Quantity must be at least 1 and the cost cannot be negative.");
                return RedirectToAction("Details", new { id = tripID });
            }

            int productID = GetOrCreateProductID(productName, category, unitType, isPerishable, unitCost, null);

            _db.TripProducts.Add(new TripProduct
            {
                TripID = tripID,
                ProductID = productID,
                UnitType = unitType,
                Quantity = quantity,
                UnitCost = unitCost
            });
            _db.SaveChanges();

            Log("Added Trip Item", "Added item to trip #" + tripID);
            return RedirectToAction("Details", new { id = tripID });
        }

        public IActionResult EditItem(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.TripProducts.Include(i => i.Product).FirstOrDefault(i => i.TripProductID == id);
            if (item == null || !OwnsTrip(item.TripID)) return RedirectToAction("Index");

            return View("~/Views/Owner/Trip/EditItem.cshtml", item);
        }

        [HttpPost]
        public IActionResult SaveItem(int id, string unitType, int quantity, decimal unitCost)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.TripProducts.FirstOrDefault(i => i.TripProductID == id);
            if (item == null || !OwnsTrip(item.TripID)) return RedirectToAction("Index");

            string error = "";
            if (quantity < 1 || unitCost < 0) error = "Quantity must be at least 1 and the cost cannot be negative.";
            else if (GetStock(item.ProductID) - item.Quantity + quantity < 0) error = "Quantity is too low. The stock would become negative.";

            if (error != "")
            {
                SetError(error);
                return RedirectToAction("EditItem", new { id = id });
            }

            item.UnitType = unitType;
            item.Quantity = quantity;
            item.UnitCost = unitCost;
            _db.SaveChanges();

            Log("Edited Trip Item", "Edited item in trip #" + item.TripID);
            return RedirectToAction("Details", new { id = item.TripID });
        }

        public IActionResult ConfirmDeleteItem(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.TripProducts.Include(i => i.Product).FirstOrDefault(i => i.TripProductID == id);
            if (item == null || !OwnsTrip(item.TripID)) return RedirectToAction("Index");

            ViewBag.Title = "Remove Item";
            ViewBag.Message = "Are you sure you want to remove this item?";
            ViewBag.Details = new List<string>
            {
                "Product: " + (item.Product != null ? item.Product.Name : ""),
                "Unit: " + item.UnitType,
                "Quantity: " + item.Quantity,
                "Unit Cost: ₱" + item.UnitCost.ToString("N2"),
                "Subtotal: ₱" + (item.Quantity * item.UnitCost).ToString("N2")
            };
            ViewBag.PostUrl = "/Trip/DeleteItem/" + id;
            ViewBag.CancelUrl = "/Trip/Details/" + item.TripID;
            ViewBag.ButtonText = "Remove";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult DeleteItem(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.TripProducts.FirstOrDefault(i => i.TripProductID == id);
            if (item == null || !OwnsTrip(item.TripID)) return RedirectToAction("Index");

            int tripID = item.TripID;
            item.Status = RecordStatus.Hidden; // soft delete
            _db.SaveChanges();

            Log("Removed Trip Item", "Removed item from trip #" + tripID);
            return RedirectToAction("Details", new { id = tripID });
        }

        public IActionResult ConfirmDelete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var trip = _db.RestockingTrips.FirstOrDefault(t => t.TripID == id && t.UserID == CurrentUserID());
            if (trip == null) return RedirectToAction("Index");

            decimal total = 0;
            var items = _db.TripProducts.Where(i => i.TripID == id).ToList();
            foreach (var item in items)
            {
                total += item.Quantity * item.UnitCost;
            }

            ViewBag.Title = "Delete Trip";
            ViewBag.Message = "Are you sure you want to delete this trip? Its items will be deleted too.";
            ViewBag.Details = new List<string>
            {
                "Date: " + trip.TripDate.ToString("MMM dd, yyyy"),
                "Destination: " + trip.Destination,
                "Travel Cost: ₱" + trip.TravelCost.ToString("N2"),
                "Items Total: ₱" + total.ToString("N2"),
                "Note: " + trip.Note
            };
            ViewBag.PostUrl = "/Trip/Delete/" + id;
            ViewBag.CancelUrl = "/Trip/Index";
            ViewBag.ButtonText = "Delete";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var trip = _db.RestockingTrips.FirstOrDefault(t => t.TripID == id && t.UserID == CurrentUserID());
            if (trip == null) return RedirectToAction("Index");

            foreach (var item in _db.TripProducts.Where(i => i.TripID == id).ToList())
            {
                item.Status = RecordStatus.Hidden;
            }
            trip.Status = RecordStatus.Hidden; // soft delete
            _db.SaveChanges();

            Log("Deleted Trip", "Trip to " + trip.Destination);
            TempData["Success"] = "Trip deleted.";
            return RedirectToAction("Index");
        }
    }
}