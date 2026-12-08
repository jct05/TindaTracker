using Microsoft.AspNetCore.Mvc;
using TindaTracker.Data;
using TindaTracker.Models;

namespace TindaTracker.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env; // gives us the project folder path for saving pictures

        public AccountController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // Validate password rules and block unsafe characters
        public static string ValidatePassword(string? password)
        {
            string pass = password ?? "";
            string safeSpecialChars = "!@#$%^&()_+-.,?~";

            if (pass.Length < 8)
                return "Password must be at least 8 characters long.";

            if (pass.Contains("--"))
                return "Password cannot contain '--' or unsafe SQL characters.";

            bool hasUpper = false;
            bool hasDigit = false;
            bool hasSpecial = false;

            foreach (char c in pass)
            {
                if (c >= 'A' && c <= 'Z')
                {
                    hasUpper = true;
                }
                else if (c >= 'a' && c <= 'z')
                {
                    continue;
                }
                else if (c >= '0' && c <= '9')
                {
                    hasDigit = true;
                }
                else if (safeSpecialChars.Contains(c))
                {
                    hasSpecial = true;
                }
                else
                {
                    return "Password contains an unsafe character. Allowed special characters: ! @ # $ % ^ & ( ) _ + - . , ? ~";
                }
            }

            if (!hasUpper)
                return "Password must include at least 1 uppercase letter.";
            if (!hasDigit)
                return "Password must include at least 1 number.";
            if (!hasSpecial)
                return "Password must include at least 1 safe special character (!@#$%^&()_+-.,?~).";

            return "";
        }

        // showing the login page
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        //sends the user credentials when submitted so that it can be validated
        //and make a session till they logout
        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            var user = _db.Users.FirstOrDefault(u => u.Username == username && u.Password == password);

            if (user == null)
            {
                // maybe this person already signed up and is still waiting for the admin
                var request = _db.SignUpRequests
                    .Where(r => r.Username == username && r.Password == password)
                    .OrderByDescending(r => r.CreatedAt)
                    .FirstOrDefault();
                if (request != null && request.Status == RequestStatus.Pending)
                {
                    ViewBag.Error = "Your sign up request is still waiting for the administrator's approval.";
                    return View();
                }
                if (request != null && request.Status == RequestStatus.Rejected)
                {
                    ViewBag.Error = "Your sign up request was rejected. You can sign up again with valid documents.";
                    return View();
                }

                // record the failed attempt (counts toward the error rate on the admin dashboard)
                string typed = username ?? "";
                if (typed.Length > 100) typed = typed.Substring(0, 100);
                Log(typed, "Failed Login", "Wrong username or password");

                ViewBag.Error = "Invalid username or password.";
                return View();
            }

            // deactivated (soft deleted) accounts cannot log in
            if (!user.IsActive)
            {
                Log(user.Username, "Failed Login", "Tried to log in to an inactive account");
                ViewBag.Error = "Your account has been deactivated. Please contact the admin to reactivate your account.";
                return View();
            }

            //making a session per user logging in and remembering them
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("FirstName", user.FirstName);
            HttpContext.Session.SetString("Role", user.Role);

            Log(user.Username, "Login", "Logged in");

            //sending the corresponfing user to their dashbords
            if (user.Role == Roles.SysAdmin)
            {
                return RedirectToAction("Dashboard", "Admin");
            }
            else
            {
                return RedirectToAction("Dashboard", "Owner");
            }
        }

        // ---------- SIGN UP ----------
        // the only file types allowed for the credential pictures
        private static readonly string[] AllowedExtensions = { ".png", ".jpg", ".jpeg" };

        // returns "" if the picture is fine, otherwise the error message
        private string CheckImage(IFormFile file, string label)
        {
            string ext = Path.GetExtension(file.FileName).ToLower();
            if (!AllowedExtensions.Contains(ext) || !file.ContentType.StartsWith("image/"))
            {
                return label + " must be a .png, .jpg or .jpeg picture.";
            }
            if (file.Length > 5 * 1024 * 1024)
            {
                return label + " is too big. The maximum size is 5 MB.";
            }
            return "";
        }

        // saves the picture in the UploadedCredentials folder (outside wwwroot so it is not public)
        // and returns the new file name
        private string SaveImage(IFormFile file)
        {
            string folder = Path.Combine(_env.ContentRootPath, CredentialFiles.FolderName);
            Directory.CreateDirectory(folder);

            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName).ToLower();
            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                file.CopyTo(stream);
            }
            return fileName;
        }

        [HttpGet]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        public IActionResult SignUp(string? firstName, string? middleName, string? lastName, string? username,
            string? password, string? confirmPassword, string? capitalRange, bool acceptTerms,
            IFormFile? barangayClearance, IFormFile? birFile, IFormFile? mayorsPermit)
        {
            // keep what they typed so the form is not empty when there is an error
            ViewBag.FirstName = firstName;
            ViewBag.MiddleName = middleName;
            ViewBag.LastName = lastName;
            ViewBag.Username = username;
            ViewBag.CapitalRange = capitalRange;

            string first = (firstName ?? "").Trim();
            string? middle = string.IsNullOrWhiteSpace(middleName) ? null : middleName.Trim();
            string last = (lastName ?? "").Trim();
            string user = (username ?? "").Trim();
            string pass = password ?? "";
            string capital = capitalRange ?? "";

            bool hasBarangay = barangayClearance != null && barangayClearance.Length > 0;
            bool hasBir = birFile != null && birFile.Length > 0;
            bool hasMayor = mayorsPermit != null && mayorsPermit.Length > 0;

            // Validate strong password rules before saving request
            string passwordError = ValidatePassword(pass);

            string error = "";
            if (first == "" || last == "" || user == "" || pass == "")
                error = "Please fill in all required fields.";
            else if (first.Length > 100 || last.Length > 100 || user.Length > 100 || (middle != null && middle.Length > 100))
                error = "Names and username can be at most 100 characters.";
            else if (passwordError != "")
                error = passwordError;
            else if (pass != confirmPassword)
                error = "The passwords do not match.";
            else if (capital != CapitalRanges.Small && capital != CapitalRanges.Big)
                error = "Please choose your store capital.";
            else if (_db.Users.Any(u => u.Username == user) ||
                     _db.SignUpRequests.Any(r => r.Username == user && r.Status == RequestStatus.Pending))
                error = "That username is already taken.";
            // Enforce capital-based document requirements for sign-up
            else if (capital == CapitalRanges.Small && !hasBarangay)
                error = "Stores with capital below PHP 30,000 must attach their Barangay Clearance.";
            else if (capital == CapitalRanges.Big && (!hasBarangay || !hasBir || !hasMayor))
                error = "Stores with capital of PHP 30,000 or more must attach Barangay Clearance, BIR Registration, and Mayor's Permit.";

            // check the type and size of every picture that was attached
            if (error == "" && hasBarangay) error = CheckImage(barangayClearance!, "Barangay Clearance");
            if (error == "" && hasBir) error = CheckImage(birFile!, "BIR registration");
            if (error == "" && hasMayor) error = CheckImage(mayorsPermit!, "Mayor's Permit");

            if (error == "" && !acceptTerms)
                error = "You must read the Terms and Conditions to the end and accept them.";

            if (error != "")
            {
                ViewBag.Error = error;
                return View();
            }

            var request = new SignUpRequest
            {
                Username = user,
                Password = pass,
                FirstName = first,
                MiddleName = middle,
                LastName = last,
                CapitalRange = capital,
                TermsAcceptedAt = DateTime.Now
            };
            if (hasBarangay) request.BarangayClearanceFile = SaveImage(barangayClearance!);
            if (hasBir) request.BirFile = SaveImage(birFile!);
            if (hasMayor) request.MayorsPermitFile = SaveImage(mayorsPermit!);

            _db.SignUpRequests.Add(request);
            _db.SaveChanges();

            Log(user, "Sign Up Request", "Submitted a sign up request");

            TempData["Success"] = "Your sign up request was sent. You can log in after the administrator accepts it.";
            return RedirectToAction("Login");
        }

        // saves an action into the activitylogs table
        private void Log(string username, string action, string description)
        {
            _db.ActivityLogs.Add(new ActivityLog
            {
                Username = username,
                Action = action,
                Description = description
            });
            _db.SaveChanges();
        }

        // logout of the user
        // ends the session when logging out
        public IActionResult Logout()
        {
            var username = HttpContext.Session.GetString("Username");
            if (username != null)
            {
                Log(username, "Logout", "Logged out");
            }

            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}