using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class DeliveryController : OwnerBase
    {
        public DeliveryController(AppDbContext db) : base(db) { }

        private decimal GetTotal(int deliveryID)
        {
            decimal total = 0;
            var lines = _db.DeliveryProducts.Where(l => l.DeliveryID == deliveryID).ToList();
            foreach (var line in lines)
            {
                total += line.Quantity * line.UnitCost;
            }
            return total;
        }

        private decimal GetPaid(int deliveryID)
        {
            decimal paid = 0;
            var payments = _db.Payments.Where(p => p.DeliveryID == deliveryID).ToList();
            foreach (var payment in payments)
            {
                paid += payment.Amount;
            }
            return paid;
        }

        private string GetStatus(decimal total, decimal paid)
        {
            if (total > 0 && paid >= total) return "Paid";
            if (paid > 0) return "Partial";
            return "Unpaid";
        }

        public IActionResult Index()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var deliveries = _db.Deliveries.Include(d => d.Supplier).Where(d => d.UserID == CurrentUserID()).OrderByDescending(d => d.DeliveryDate).ToList();

            var totals = new Dictionary<int, decimal>();
            var paids = new Dictionary<int, decimal>();
            var statuses = new Dictionary<int, string>();
            foreach (var d in deliveries)
            {
                decimal total = GetTotal(d.DeliveryID);
                decimal paid = GetPaid(d.DeliveryID);
                totals[d.DeliveryID] = total;
                paids[d.DeliveryID] = paid;
                statuses[d.DeliveryID] = GetStatus(total, paid);
            }
            ViewBag.Totals = totals;
            ViewBag.Paids = paids;
            ViewBag.Statuses = statuses;

            return View("~/Views/Owner/Delivery/Index.cshtml", deliveries);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            if (!_db.Suppliers.Any(s => s.UserID == CurrentUserID()))
            {
                SetError("Add a supplier first before recording a delivery.");
                return RedirectToAction("Index");
            }

            ViewBag.Suppliers = _db.Suppliers.Where(s => s.UserID == CurrentUserID()).OrderBy(s => s.Name).ToList();
            return View("~/Views/Owner/Delivery/Form.cshtml", new Delivery());
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var delivery = _db.Deliveries.FirstOrDefault(d => d.DeliveryID == id && d.UserID == CurrentUserID());
            if (delivery == null) return RedirectToAction("Index");

            ViewBag.Suppliers = _db.Suppliers.Where(s => s.UserID == CurrentUserID()).OrderBy(s => s.Name).ToList();
            return View("~/Views/Owner/Delivery/Form.cshtml", delivery);
        }

        [HttpPost]
        public IActionResult Save(int id, int supplierID, DateTime deliveryDate, string invoiceNo)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            Delivery? delivery;
            if (id == 0)
            {
                delivery = new Delivery();
                delivery.UserID = CurrentUserID();
                _db.Deliveries.Add(delivery);
            }
            else
            {
                delivery = _db.Deliveries.FirstOrDefault(d => d.DeliveryID == id && d.UserID == CurrentUserID());
                if (delivery == null) return RedirectToAction("Index");
            }

            delivery.SupplierID = supplierID;
            delivery.DeliveryDate = deliveryDate;
            delivery.InvoiceNo = invoiceNo;
            _db.SaveChanges();

            Log(id == 0 ? "Added Delivery" : "Edited Delivery", "Invoice: " + invoiceNo);

            if (id == 0) return RedirectToAction("Details", new { id = delivery.DeliveryID });
            return RedirectToAction("Index");
        }

        public IActionResult Details(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var delivery = _db.Deliveries.Include(d => d.Supplier).FirstOrDefault(d => d.DeliveryID == id && d.UserID == CurrentUserID());
            if (delivery == null) return RedirectToAction("Index");

            decimal total = GetTotal(id);
            decimal paid = GetPaid(id);

            ViewBag.Items = _db.DeliveryProducts.Include(i => i.Product).Where(i => i.DeliveryID == id).ToList();
            ViewBag.Payments = _db.Payments.Where(p => p.DeliveryID == id).OrderByDescending(p => p.PaymentDate).ToList();
            ViewBag.Products = _db.Products.Where(p => p.UserID == CurrentUserID()).OrderBy(p => p.Name).ToList();
            ViewBag.Total = total;
            ViewBag.Paid = paid;
            ViewBag.Balance = total - paid;
            ViewBag.Status = GetStatus(total, paid);
            return View("~/Views/Owner/Delivery/Details.cshtml", delivery);
        }

        [HttpPost]
        public IActionResult AddItem(int deliveryID, string productName, string category, string unitType, bool isPerishable, int quantity, decimal unitCost)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");
            if (!OwnsDelivery(deliveryID)) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(productName) || productName.Trim().Length > 45)
            {
                SetError("Enter a product name (up to 45 characters).");
                return RedirectToAction("Details", new { id = deliveryID });
            }

            if (quantity < 1 || unitCost < 0)
            {
                SetError("Quantity must be at least 1 and the cost cannot be negative.");
                return RedirectToAction("Details", new { id = deliveryID });
            }

            var delivery = _db.Deliveries.First(d => d.DeliveryID == deliveryID);
            int productID = GetOrCreateProductID(productName, category, unitType, isPerishable, unitCost, delivery.SupplierID);

            _db.DeliveryProducts.Add(new DeliveryProduct
            {
                DeliveryID = deliveryID,
                ProductID = productID,
                UnitType = unitType,
                Quantity = quantity,
                UnitCost = unitCost,
                UserID = CurrentUserID()
            });
            _db.SaveChanges();

            Log("Added Delivery Item", "Added item to delivery #" + deliveryID);
            return RedirectToAction("Details", new { id = deliveryID });
        }

        public IActionResult EditItem(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.DeliveryProducts.Include(i => i.Product).FirstOrDefault(i => i.DeliveryProductID == id);
            if (item == null || !OwnsDelivery(item.DeliveryID)) return RedirectToAction("Index");

            return View("~/Views/Owner/Delivery/EditItem.cshtml", item);
        }

        [HttpPost]
        public IActionResult SaveItem(int id, string unitType, int quantity, decimal unitCost)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.DeliveryProducts.FirstOrDefault(i => i.DeliveryProductID == id);
            if (item == null || !OwnsDelivery(item.DeliveryID)) return RedirectToAction("Index");

            string error = "";
            if (quantity < 1 || unitCost < 0) error = "Quantity must be at least 1 and the cost cannot be negative.";
            else if (GetStock(item.ProductID) - item.Quantity + quantity < 0) error = "Quantity is too low. The stock would become negative.";
            else if (GetTotal(item.DeliveryID) - (item.Quantity * item.UnitCost) + (quantity * unitCost) < GetPaid(item.DeliveryID)) error = "The total cannot be lower than the amount already paid.";

            if (error != "")
            {
                SetError(error);
                return RedirectToAction("EditItem", new { id = id });
            }

            item.UnitType = unitType;
            item.Quantity = quantity;
            item.UnitCost = unitCost;
            _db.SaveChanges();

            Log("Edited Delivery Item", "Edited item in Delivery #" + item.DeliveryID);
            return RedirectToAction("Details", new { id = item.DeliveryID });
        }

        public IActionResult ConfirmDeleteItem(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.DeliveryProducts.Include(i => i.Product).FirstOrDefault(i => i.DeliveryProductID == id);
            if (item == null || !OwnsDelivery(item.DeliveryID)) return RedirectToAction("Index");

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
            ViewBag.PostUrl = "/Delivery/DeleteItem/" + id;
            ViewBag.CancelUrl = "/Delivery/Details/" + item.DeliveryID;
            ViewBag.ButtonText = "Remove";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult DeleteItem(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var item = _db.DeliveryProducts.FirstOrDefault(i => i.DeliveryProductID == id);
            if (item == null || !OwnsDelivery(item.DeliveryID)) return RedirectToAction("Index");

            int deliveryID = item.DeliveryID;
            item.Status = RecordStatus.Hidden; // soft delete
            _db.SaveChanges();

            Log("Removed Delivery Item", "Removed item from delivery #" + deliveryID);
            return RedirectToAction("Details", new { id = deliveryID });
        }

        [HttpPost]
        public IActionResult AddPayment(int deliveryID, DateTime paymentDate, decimal amount, string paymentMethod, string notes)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");
            if (!OwnsDelivery(deliveryID)) return RedirectToAction("Index");

            decimal balance = GetTotal(deliveryID) - GetPaid(deliveryID);

            if (paymentDate.Date < DateTime.Today)
            {
                SetError("Payment date cannot be earlier than today.");
                return RedirectToAction("Details", new { id = deliveryID });
            }

            if (amount <= 0)
            {
                SetError("Payment amount must be more than zero.");
                return RedirectToAction("Details", new { id = deliveryID });
            }

            if (amount > balance)
            {
                SetError("Payment is more than the remaining balance (₱" + balance.ToString("N2") + ").");
                return RedirectToAction("Details", new { id = deliveryID });
            }

            _db.Payments.Add(new Payment
            {
                DeliveryID = deliveryID,
                PaymentDate = paymentDate,
                Amount = amount,
                PaymentMethod = paymentMethod,
                Notes = notes,
                UserID = CurrentUserID()
            });
            _db.SaveChanges();

            Log("Added Payment", "₱" + amount.ToString("N2") + " paid on delivery #" + deliveryID);
            TempData["Success"] = "Payment recorded.";
            return RedirectToAction("Details", new { id = deliveryID });
        }

        public IActionResult EditPayment(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var payment = _db.Payments.FirstOrDefault(p => p.PaymentID == id);
            if (payment == null || !OwnsDelivery(payment.DeliveryID)) return RedirectToAction("Index");

            return View("~/Views/Owner/Delivery/EditPayment.cshtml", payment);
        }

        [HttpPost]
        public IActionResult SavePayment(int id, DateTime paymentDate, decimal amount, string paymentMethod, string notes)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var payment = _db.Payments.FirstOrDefault(p => p.PaymentID == id);
            if (payment == null || !OwnsDelivery(payment.DeliveryID)) return RedirectToAction("Index");

            decimal balance = GetTotal(payment.DeliveryID) - GetPaid(payment.DeliveryID) + payment.Amount;

            string error = "";
            if (paymentDate.Date < DateTime.Today) error = "Payment date cannot be earlier than today.";
            else if (amount <= 0) error = "Payment amount must be more than zero.";
            else if (amount > balance) error = "Payment is more than the remaining balance (₱" + balance.ToString("N2") + ").";

            if (error != "")
            {
                SetError(error);
                return RedirectToAction("EditPayment", new { id = id });
            }

            payment.PaymentDate = paymentDate;
            payment.Amount = amount;
            payment.PaymentMethod = paymentMethod;
            payment.Notes = notes;
            _db.SaveChanges();

            Log("Edited Payment", "₱" + amount.ToString("N2") + " on delivery #" + payment.DeliveryID);
            TempData["Success"] = "Payment updated.";
            return RedirectToAction("Details", new { id = payment.DeliveryID });
        }

        public IActionResult ConfirmDeletePayment(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var payment = _db.Payments.FirstOrDefault(p => p.PaymentID == id);
            if (payment == null || !OwnsDelivery(payment.DeliveryID)) return RedirectToAction("Index");

            ViewBag.Title = "Remove Payment";
            ViewBag.Message = "Are you sure you want to remove this payment?";
            ViewBag.Details = new List<string>
            {
                "Date: " + payment.PaymentDate.ToString("MMM dd, yyyy"),
                "Amount: ₱" + payment.Amount.ToString("N2"),
                "Method: " + payment.PaymentMethod,
                "Notes: " + payment.Notes
            };
            ViewBag.PostUrl = "/Delivery/DeletePayment/" + id;
            ViewBag.CancelUrl = "/Delivery/Details/" + payment.DeliveryID;
            ViewBag.ButtonText = "Remove";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult DeletePayment(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var payment = _db.Payments.FirstOrDefault(p => p.PaymentID == id);
            if (payment == null || !OwnsDelivery(payment.DeliveryID)) return RedirectToAction("Index");

            int deliveryID = payment.DeliveryID;
            payment.Status = RecordStatus.Hidden; // soft delete
            _db.SaveChanges();

            Log("Removed Payment", "Removed payment from delivery #" + deliveryID);
            return RedirectToAction("Details", new { id = deliveryID });
        }

        public IActionResult ConfirmDelete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var delivery = _db.Deliveries.Include(d => d.Supplier).FirstOrDefault(d => d.DeliveryID == id && d.UserID == CurrentUserID());
            if (delivery == null) return RedirectToAction("Index");

            ViewBag.Title = "Delete Delivery";
            ViewBag.Message = "Are you sure you want to delete this delivery? Its items and payments will be deleted too.";
            ViewBag.Details = new List<string>
            {
                "Invoice: " + delivery.InvoiceNo,
                "Supplier: " + (delivery.Supplier != null ? delivery.Supplier.Name : ""),
                "Date: " + delivery.DeliveryDate.ToString("MMM dd, yyyy"),
                "Total: ₱" + GetTotal(id).ToString("N2"),
                "Paid: ₱" + GetPaid(id).ToString("N2")
            };
            ViewBag.PostUrl = "/Delivery/Delete/" + id;
            ViewBag.CancelUrl = "/Delivery/Index";
            ViewBag.ButtonText = "Delete";
            return View("~/Views/Owner/ConfirmDelete.cshtml");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (!IsOwner()) return RedirectToAction("Login", "Account");

            var delivery = _db.Deliveries.FirstOrDefault(d => d.DeliveryID == id && d.UserID == CurrentUserID());
            if (delivery == null) return RedirectToAction("Index");

            foreach (var payment in _db.Payments.Where(p => p.DeliveryID == id).ToList())
            {
                payment.Status = RecordStatus.Hidden;
            }
            foreach (var item in _db.DeliveryProducts.Where(i => i.DeliveryID == id).ToList())
            {
                item.Status = RecordStatus.Hidden;
            }
            delivery.Status = RecordStatus.Hidden; // soft delete
            _db.SaveChanges();

            Log("Deleted Delivery", "Invoice: " + delivery.InvoiceNo);
            TempData["Success"] = "Delivery deleted.";
            return RedirectToAction("Index");
        }
    }
}