using Microsoft.AspNetCore.Mvc;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class OwnerBase : Controller
    {
        protected readonly AppDbContext _db;

        public OwnerBase(AppDbContext db)
        {
            _db = db;
        }

        protected bool IsOwner()
        {
            return HttpContext.Session.GetString("Role") == Roles.Owner;
        }

        private int _userID = 0;

        protected int CurrentUserID()
        {
            if (_userID == 0)
            {
                var username = HttpContext.Session.GetString("Username");
                _userID = _db.Users.First(u => u.Username == username).UserID;
            }
            return _userID;
        }

        protected bool OwnsTrip(int tripID)
        {
            return _db.RestockingTrips.Any(t => t.TripID == tripID && t.UserID == CurrentUserID());
        }

        protected bool OwnsDelivery(int deliveryID)
        {
            return _db.Deliveries.Any(d => d.DeliveryID == deliveryID && d.UserID == CurrentUserID());
        }

        protected int GetOrCreateProductID(string productName, string category, string unitType, bool isPerishable, decimal unitCost, int? supplierID)
        {
            productName = productName.Trim();
            var product = _db.Products.FirstOrDefault(p => p.UserID == CurrentUserID() && p.Name == productName);

            if (product == null)
            {
                product = new Product
                {
                    UserID = CurrentUserID(),
                    Name = productName,
                    UnitType = unitType,
                    Category = string.IsNullOrWhiteSpace(category) ? "Others" : category.Trim(),
                    SupplierID = supplierID,
                    IsPerishable = isPerishable,
                    UnitCost = unitCost
                };
                _db.Products.Add(product);
                _db.SaveChanges();
                Log("Added Product", "Product: " + productName + " (from Product entry)");
            }
            else
            {
                product.UnitCost = unitCost;
                _db.SaveChanges();
            }
            return product.ProductID;
        }

        protected int GetStock(int productID)
        {
            int starting = _db.Products.Where(p => p.ProductID == productID).Select(p => p.Quantity).FirstOrDefault();
            int bought = _db.TripProducts.Where(t => t.ProductID == productID).Sum(t => t.Quantity);
            int delivered = _db.DeliveryProducts.Where(d => d.ProductID == productID).Sum(d => d.Quantity);
            int spoiled = _db.SpoilageRecords.Where(r => r.ProductID == productID).Sum(r => r.Quantity);
            return starting + bought + delivered - spoiled;
        }

        // shows an error message to the owner and records it in the activity log
        // (the admin dashboard uses these logs to compute the error rate)
        protected void SetError(string message)
        {
            TempData["Error"] = message;
            Log("Error", message);
        }

        protected void Log(string action, string description)
        {
            var username = HttpContext.Session.GetString("Username") ?? "unknown";
            _db.ActivityLogs.Add(new ActivityLog
            {
                Username = username,
                Action = action,
                Description = description
            });
            _db.SaveChanges();
        }
    }
}