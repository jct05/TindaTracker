using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env; // gives us the project folder path to read the pictures

        public AdminController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // saves an action into the activity_logs table
        private void Log(string action, string description)
        {
            var username = HttpContext.Session.GetString("Username") ?? "unknown";
            if (description.Length > 255) description = description.Substring(0, 255);
            _db.ActivityLogs.Add(new ActivityLog
            {
                Username = username,
                Action = action,
                Description = description
            });
            _db.SaveChanges();
        }

        // ---------- DASHBOARD ----------
        public IActionResult Dashboard()
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            // stat cards: active and inactive store owners
            ViewBag.ActiveOwners = _db.Users.Count(u => u.Role == Roles.Owner && u.IsActive);
            ViewBag.InactiveOwners = _db.Users.Count(u => u.Role == Roles.Owner && !u.IsActive);

            // stat card: error rate = (failed logins + other errors) / all activities x 100
            int totalActivities = _db.ActivityLogs.Count();
            int errorCount = _db.ActivityLogs.Count(a => a.Action == "Failed Login" || a.Action == "Error");
            double errorRate = 0;
            if (totalActivities > 0)
            {
                errorRate = errorCount * 100.0 / totalActivities;
            }
            ViewBag.ErrorRate = errorRate.ToString("0.0");
            ViewBag.ErrorCount = errorCount;
            ViewBag.TotalActivities = totalActivities;

            // RAM: memory used by this app vs the total RAM available to it
            double ramUsedMB = Process.GetCurrentProcess().WorkingSet64 / 1024.0 / 1024.0;
            double ramTotalMB = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0;
            ViewBag.RamUsed = Math.Round(ramUsedMB).ToString("N0");
            ViewBag.RamTotal = Math.Round(ramTotalMB).ToString("N0");
            ViewBag.RamPercent = ramTotalMB > 0 ? (int)Math.Round(ramUsedMB * 100 / ramTotalMB) : 0;

            // Storage: used space of the drive where the app is running
            string driveRoot = Path.GetPathRoot(AppContext.BaseDirectory) ?? "C:\\";
            var drive = new DriveInfo(driveRoot);
            double diskTotalGB = drive.TotalSize / 1024.0 / 1024.0 / 1024.0;
            double diskUsedGB = (drive.TotalSize - drive.AvailableFreeSpace) / 1024.0 / 1024.0 / 1024.0;
            ViewBag.DiskUsed = diskUsedGB.ToString("N1");
            ViewBag.DiskTotal = diskTotalGB.ToString("N1");
            ViewBag.DiskPercent = diskTotalGB > 0 ? (int)Math.Round(diskUsedGB * 100 / diskTotalGB) : 0;

            // bar chart: logins for each of the last 7 days
            var dayLabels = new List<string>();
            var loginCounts = new List<int>();
            for (int i = 6; i >= 0; i--)
            {
                var day = DateTime.Today.AddDays(-i);
                var nextDay = day.AddDays(1);
                dayLabels.Add(day.ToString("MMM dd"));
                loginCounts.Add(_db.ActivityLogs.Count(a => a.Action == "Login" && a.CreatedAt >= day && a.CreatedAt < nextDay));
            }
            ViewBag.DayLabels = dayLabels;
            ViewBag.LoginCounts = loginCounts;

            // doughnut chart: logins, logouts, errors, and everything else
            int logins = _db.ActivityLogs.Count(a => a.Action == "Login");
            int logouts = _db.ActivityLogs.Count(a => a.Action == "Logout");
            ViewBag.DonutData = new List<int> { logins, logouts, errorCount, totalActivities - logins - logouts - errorCount };

            // pending sign up requests (accepted and rejected ones only show on the Sign Up Requests page)
            ViewBag.PendingRequests = _db.SignUpRequests
                .Where(r => r.Status == RequestStatus.Pending)
                .OrderBy(r => r.CreatedAt)
                .ToList();

            // recent activity table
            var recent = _db.ActivityLogs.OrderByDescending(a => a.CreatedAt).Take(8).ToList();
            return View(recent);
        }

        // ---------- OWNER ACCOUNTS LIST ----------
        public IActionResult OwnerAccounts()
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owners = _db.Users.Where(u => u.Role == Roles.Owner).ToList();
            return View(owners);
        }

        // ---------- CREATE ----------
        [HttpGet]
        public IActionResult CreateOwnerAccount()
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        [HttpPost]
        public IActionResult CreateOwnerAccount(string username, string password, string firstName, string middleName, string lastName)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.Username = username;
            ViewBag.FirstName = firstName;
            ViewBag.MiddleName = middleName;
            ViewBag.LastName = lastName;

            if (_db.Users.Any(u => u.Username == username))
            {
                ViewBag.Error = "That username is already taken.";
                return View();
            }

            // Validate password strength before creating owner account
            string passwordError = AccountController.ValidatePassword(password);
            if (passwordError != "")
            {
                ViewBag.Error = passwordError;
                return View();
            }

            var owner = new User
            {
                Username = username,
                Password = password,
                FirstName = firstName,
                MiddleName = middleName,
                LastName = lastName,
                Role = Roles.Owner
            };

            _db.Users.Add(owner);
            _db.SaveChanges();

            Log("Created Owner", "Created owner account: " + username);

            return RedirectToAction("OwnerAccounts");
        }

        // ---------- EDIT ----------
        [HttpGet]
        public IActionResult EditOwnerAccount(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owner = _db.Users.FirstOrDefault(u => u.UserID == id && u.Role == Roles.Owner);
            if (owner == null)
            {
                return RedirectToAction("OwnerAccounts");
            }

            return View(owner);
        }

        [HttpPost]
        public IActionResult EditOwnerAccount(int id, string username, string firstName, string middleName, string lastName)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owner = _db.Users.FirstOrDefault(u => u.UserID == id && u.Role == Roles.Owner);
            if (owner == null)
            {
                return RedirectToAction("OwnerAccounts");
            }

            if (_db.Users.Any(u => u.Username == username && u.UserID != id))
            {
                ViewBag.Error = "That username is already taken.";
                return View(owner);
            }

            owner.Username = username;
            owner.FirstName = firstName;
            owner.MiddleName = middleName;
            owner.LastName = lastName;
            _db.SaveChanges();

            Log("Edited Owner", "Edited owner account: " + username);

            return RedirectToAction("OwnerAccounts");
        }

        // ---------- RESET OWNER PASSWORD ----------
        [HttpGet]
        public IActionResult ResetPassword(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owner = _db.Users.FirstOrDefault(u => u.UserID == id && u.Role == Roles.Owner);
            if (owner == null)
            {
                return RedirectToAction("OwnerAccounts");
            }

            return View(owner);
        }

        [HttpPost]
        public IActionResult ResetPassword(int id, string newPassword)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owner = _db.Users.FirstOrDefault(u => u.UserID == id && u.Role == Roles.Owner);
            if (owner == null)
            {
                return RedirectToAction("OwnerAccounts");
            }

            // Validate password strength before resetting owner password
            string passwordError = AccountController.ValidatePassword(newPassword);
            if (passwordError != "")
            {
                ViewBag.Error = passwordError;
                return View(owner);
            }

            owner.Password = newPassword;
            _db.SaveChanges();

            Log("Reset Password", "Reset password of owner: " + owner.Username);

            return RedirectToAction("OwnerAccounts");
        }

        // ---------- DELETE ----------
        [HttpGet]
        public IActionResult DeleteOwnerAccount(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owner = _db.Users.FirstOrDefault(u => u.UserID == id && u.Role == Roles.Owner);
            if (owner == null)
            {
                TempData["Error"] = "Owner account not found.";
                return RedirectToAction("OwnerAccounts");
            }

            return View(owner);
        }

        // ---------- Perform the deletion ----------
        [HttpPost]
        public IActionResult DeleteOwnerAccountConfirmed(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owner = _db.Users.FirstOrDefault(u => u.UserID == id && u.Role == Roles.Owner);
            if (owner != null)
            {
                owner.IsActive = false; // soft delete: keep the account and its records
                _db.SaveChanges();

                Log("Deactivated Owner", "Deactivated owner account: " + owner.Username);
                TempData["Success"] = "Store owner account deactivated.";
            }
            else
            {
                TempData["Error"] = "Account not found.";
            }

            return RedirectToAction("OwnerAccounts");
        }

        // ---------- SIGN UP REQUESTS ----------
        [HttpGet]
        public IActionResult SignUpRequests(string? search, string? status)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            IQueryable<SignUpRequest> requests = _db.SignUpRequests;

            if (!string.IsNullOrWhiteSpace(status))
            {
                requests = requests.Where(r => r.Status == status);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                requests = requests.Where(r => r.Username.Contains(search)
                                            || r.FirstName.Contains(search)
                                            || r.LastName.Contains(search));
            }

            ViewBag.Search = search;
            ViewBag.Status = status;

            var list = requests.OrderByDescending(r => r.CreatedAt).ToList();
            return View(list);
        }

        // ---------- VIEW ONE REQUEST (credentials + accept / reject) ----------
        [HttpGet]
        public IActionResult ViewSignUpRequest(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var request = _db.SignUpRequests.FirstOrDefault(r => r.RequestID == id);
            if (request == null)
            {
                TempData["Error"] = "Request not found.";
                return RedirectToAction("SignUpRequests");
            }

            return View(request);
        }

        [HttpPost]
        public IActionResult AcceptSignUp(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var request = _db.SignUpRequests.FirstOrDefault(r => r.RequestID == id);
            if (request == null || request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "This request was already reviewed.";
                return RedirectToAction("SignUpRequests");
            }

            if (_db.Users.Any(u => u.Username == request.Username))
            {
                TempData["Error"] = "Cannot accept: the username \"" + request.Username + "\" is already taken. Reject this request instead.";
                return RedirectToAction("ViewSignUpRequest", new { id = id });
            }

            // make the store owner account from the request
            _db.Users.Add(new User
            {
                Username = request.Username,
                Password = request.Password,
                FirstName = request.FirstName,
                MiddleName = request.MiddleName,
                LastName = request.LastName,
                Role = Roles.Owner
            });

            request.Status = RequestStatus.Accepted;
            request.ReviewedAt = DateTime.Now;
            request.ReviewedBy = HttpContext.Session.GetString("Username");
            _db.SaveChanges();

            Log("Accepted Sign Up", "Accepted sign up request of: " + request.Username);
            TempData["Success"] = "Request accepted. The store owner account was created.";
            return RedirectToAction("SignUpRequests");
        }

        // Show rejection confirmation view for pending request
        [HttpGet]
        public IActionResult RejectSignUpRequest(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var request = _db.SignUpRequests.FirstOrDefault(r => r.RequestID == id);
            if (request == null || request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "This request was already reviewed or not found.";
                return RedirectToAction("SignUpRequests");
            }

            return View(request);
        }

        [HttpPost]
        public IActionResult RejectSignUp(int id, string? reason)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var request = _db.SignUpRequests.FirstOrDefault(r => r.RequestID == id);
            if (request == null || request.Status != RequestStatus.Pending)
            {
                TempData["Error"] = "This request was already reviewed.";
                return RedirectToAction("SignUpRequests");
            }

            string cleanReason = (reason ?? "").Trim();
            if (cleanReason == "")
            {
                ViewBag.Error = "Please enter a reason for rejecting this request.";
                return View("RejectSignUpRequest", request);
            }

            request.Status = RequestStatus.Rejected;
            request.ReviewedAt = DateTime.Now;
            request.ReviewedBy = HttpContext.Session.GetString("Username");
            _db.SaveChanges();

            Log("Rejected Sign Up", "Rejected sign up request of: " + request.Username + " (Reason: " + cleanReason + ")");
            TempData["Success"] = "Request rejected.";
            return RedirectToAction("SignUpRequests");
        }

        // ---------- SHOW A CREDENTIAL PICTURE (admin only) ----------
        [HttpGet]
        public IActionResult Credential(string? file)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            // Path.GetFileName removes any folder part, so nobody can open other files on the server
            string safeName = Path.GetFileName(file ?? "");
            string path = Path.Combine(_env.ContentRootPath, CredentialFiles.FolderName, safeName);
            if (safeName == "" || !System.IO.File.Exists(path))
            {
                return NotFound();
            }

            string type = Path.GetExtension(safeName).ToLower() == ".png" ? "image/png" : "image/jpeg";
            return PhysicalFile(path, type);
        }

        // ---------- REACTIVATE ----------
        [HttpPost]
        public IActionResult ActivateOwnerAccount(int id)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var owner = _db.Users.FirstOrDefault(u => u.UserID == id && u.Role == Roles.Owner);
            if (owner != null)
            {
                owner.IsActive = true;
                _db.SaveChanges();

                Log("Activated Owner", "Reactivated owner account: " + owner.Username);
                TempData["Success"] = "Store owner account reactivated.";
            }

            return RedirectToAction("OwnerAccounts");
        }

        // ---------- CHANGE THE ADMIN OWN PASSWORD ----------
        [HttpGet]
        public IActionResult ChangePassword()
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            var username = HttpContext.Session.GetString("Username");
            var admin = _db.Users.FirstOrDefault(u => u.Username == username && u.Role == Roles.SysAdmin);
            if (admin == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (admin.Password != currentPassword)
            {
                ViewBag.Error = "Current password is incorrect.";
                return View();
            }

            // Validate new password strength before updating admin
            string passwordError = AccountController.ValidatePassword(newPassword);
            if (passwordError != "")
            {
                ViewBag.Error = passwordError;
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "The new passwords do not match.";
                return View();
            }

            admin.Password = newPassword;
            _db.SaveChanges();

            Log("Changed Password", "Admin changed own password");

            ViewBag.Success = "Password changed successfully.";
            return View();
        }

        // ---------- ACTIVITY LOGS (with filters) ----------
        [HttpGet]
        public IActionResult ActivityLogs(string? username, string? actionType, DateTime? fromDate, DateTime? toDate)
        {
            if (HttpContext.Session.GetString("Role") != Roles.SysAdmin)
            {
                return RedirectToAction("Login", "Account");
            }

            // start with all logs, then narrow them down for every filter that was filled in
            IQueryable<ActivityLog> logs = _db.ActivityLogs;

            if (!string.IsNullOrWhiteSpace(username))
            {
                logs = logs.Where(a => a.Username.Contains(username));
            }
            if (!string.IsNullOrWhiteSpace(actionType))
            {
                logs = logs.Where(a => a.Action == actionType);
            }
            if (fromDate != null)
            {
                logs = logs.Where(a => a.CreatedAt >= fromDate.Value.Date);
            }
            if (toDate != null)
            {
                logs = logs.Where(a => a.CreatedAt < toDate.Value.Date.AddDays(1));
            }

            // values for the filter boxes
            ViewBag.Username = username;
            ViewBag.ActionType = actionType;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.ActionTypes = _db.ActivityLogs.Select(a => a.Action).Distinct().OrderBy(a => a).ToList();

            var result = logs.OrderByDescending(a => a.CreatedAt).ToList();
            return View(result);
        }
    }
}