using Microsoft.AspNetCore.Mvc;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class OwnerController : OwnerBase
    {
        public OwnerController(AppDbContext db) : base(db) { }

        public IActionResult Dashboard(string period = "month")
        {
            if (!IsOwner())
            {
                return RedirectToAction("Login", "Account");
            }

            int me = CurrentUserID();

            // Work out the start date from the filter
            DateTime startDate = DateTime.MinValue;
            if (period == "week")
                startDate = DateTime.Today.AddDays(-7);
            else if (period == "month")
                startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            var model = new OwnerDashboard();
            model.Period = period;

            // Restocking spend = items bought + travel cost
            var trips = _db.RestockingTrips.Where(t => t.UserID == me && t.TripDate >= startDate).ToList();
            foreach (var trip in trips)
            {
                var items = _db.TripProducts.Where(i => i.TripID == trip.TripID).ToList();
                foreach (var item in items)
                {
                    model.RestockingSpend += item.Quantity * item.UnitCost;
                }
                model.RestockingSpend += trip.TravelCost;
            }

            // Payments made to suppliers within the period
            var payments = _db.Payments.Where(p => p.PaymentDate >= startDate && p.Delivery!.UserID == me).ToList();
            foreach (var payment in payments)
            {
                model.PaymentsMade += payment.Amount;
            }

            // Spoilage loss = quantity x the unit cost saved on the record
            var spoilages = _db.SpoilageRecords.Where(s => s.UserID == me && s.DateDiscarded >= startDate).ToList();
            foreach (var spoilage in spoilages)
            {
                model.SpoilageLoss += spoilage.Quantity * spoilage.UnitCost;
            }

            // Filter suppliers by current logged-in store owner
            var suppliers = _db.Suppliers.Where(s => s.UserID == me).ToList();
            foreach (var supplier in suppliers)
            {
                decimal supplierBalance = 0;
                var deliveries = _db.Deliveries.Where(d => d.SupplierID == supplier.SupplierID && d.UserID == CurrentUserID()).ToList();

                foreach (var delivery in deliveries)
                {
                    decimal total = 0;
                    var lines = _db.DeliveryProducts.Where(l => l.DeliveryID == delivery.DeliveryID).ToList();
                    foreach (var line in lines)
                    {
                        total += line.Quantity * line.UnitCost;
                    }

                    decimal paid = 0;
                    var deliveryPayments = _db.Payments.Where(p => p.DeliveryID == delivery.DeliveryID).ToList();
                    foreach (var p in deliveryPayments)
                    {
                        paid += p.Amount;
                    }

                    supplierBalance += total - paid;

                    // Recent deliveries table
                    if (delivery.DeliveryDate >= startDate)
                    {
                        string status = "Unpaid";
                        if (total > 0 && paid >= total) status = "Paid";
                        else if (paid > 0) status = "Partial";

                        model.RecentDeliveries.Add(new DeliveryRow
                        {
                            InvoiceNo = delivery.InvoiceNo,
                            SupplierName = supplier.Name,
                            DeliveryDate = delivery.DeliveryDate,
                            Total = total,
                            Paid = paid,
                            Status = status
                        });
                    }
                }

                model.TotalDebt += supplierBalance;
                if (supplierBalance > 0)
                {
                    model.SupplierNames.Add(supplier.Name);
                    model.SupplierBalances.Add(supplierBalance);
                }
            }

            model.RecentDeliveries = model.RecentDeliveries
                .OrderByDescending(d => d.DeliveryDate).Take(10).ToList();

            return View(model);
        }
    }
}