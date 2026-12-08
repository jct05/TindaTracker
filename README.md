# TindaTracker

**Restocking, Supply Delivery, Waste Tracking, and Credit Obligation System for Home-Based Sari-Sari Stores**

TindaTracker is a locally hosted ASP.NET Core MVC web application built for home-based sari-sari stores in **Calapan City, Oriental Mindoro**. Unlike conventional customer-facing Point of Sale (POS) systems, TindaTracker focuses on **backend operational visibility**—helping store owners monitor wholesale restocking expenses, reconcile supplier deliveries and partial payments, and quantify financial losses from perishable inventory spoilage.

---

## Statement of the Problem

Many home-based sari-sari store owners still track restocking expenses, vendor credits, and spoiled goods in notebooks or from memory—obscuring cash outflows, leaving supplier debts unmonitored, and hiding losses from expired or damaged stock.

TindaTracker addresses four core operational challenges:
1. Recording and itemizing bulk wholesale restocking trips (e.g., trips to Nuciti) alongside travel costs.
2. Logging incoming direct vendor deliveries (e.g., cigarettes, bread) and tracking partial payments and remaining credit balances.
3. Monitoring perishable inventory waste (e.g., discarded moldy bread) and calculating exact financial losses.
4. Providing centralized summaries of cash outflows, active supplier debts, and spoilage losses across weekly, monthly, and all-time periods.

---

## Key Features

### Store Owner Module
* **Cash Outflow & Debt Dashboard:** Period-filtered (`This Week`, `This Month`, `All Time`) overview of restocking spend, payments to suppliers, unpaid supplier debt, and spoilage loss, complete with a per-supplier unpaid balance bar chart and recent deliveries table.
* **Restocking Trip Management:** Records bulk wholesale purchases, itemized product costs, and associated travel/transportation expenses.
* **Supplier Delivery & Credit Tracking:** Logs vendor deliveries, invoice numbers, itemized products, and partial/full payments (`Cash`, `GCash`) with automatic balance and payment status calculation (`Paid`, `Partial`, `Unpaid`).
* **Spoilage & Waste Monitoring:** Tracks discarded perishable goods against available stock and automatically computes financial loss using unit cost history.
* **Product & Supplier Management:** Maintains store products, stock levels, perishability flags, and supplier contacts.
* **Soft-Delete Status Clarity:** Operational records use an explicit `Status` (`Active` / `Hidden`) instead of hard deletion so historical data integrity is preserved in the database while hidden records stay off the user end.

### Store Owner Self-Registration & Account Security
* **Capital-Based Credential Verification:**
  * Stores with capital **below ₱30,000** must upload a **Barangay Clearance**.
  * Stores with capital of **₱30,000 or more** must upload **all three credentials** (**Barangay Clearance**, **BIR Registration**, and **Mayor's Permit**).
  * Uploaded images (`.png`, `.jpg`, `.jpeg`, max 5 MB) are stored outside `wwwroot` in `UploadedCredentials/` and are accessible only to the System Administrator.
* **Terms & Conditions Scroll Gate:** Applicants must scroll to the bottom of the Data Privacy Notice (aligned with RA 10173) before accepting.
* **Strong Password Validation & Toggles:** Enforces at least 8 characters, 1 uppercase letter, 1 number, and 1 safe special character while blocking unsafe SQL-injection characters, paired with show/hide password eye toggles on all password fields.
* **Account Status Handling:** Deactivated store owners (`IsActive = false`) are blocked from logging in and shown a clear prompt to contact the administrator for reactivation.

### System Administrator Module
* **Admin Dashboard:** Displays active/inactive store owner counts, system **Error Rate %** (`(Failed Logins + Errors) / Total Activities`), live **RAM** and **Storage** usage bars, 7-day login trends, an activity breakdown doughnut chart, and pending sign-up requests.
* **Sign-Up Request Review Workflow:** Filterable (`Pending`, `Accepted`, `Rejected`) queue with full-size credential inspection, approval (which creates the owner account), and a dedicated rejection view capturing the rejection reason.
* **Activity Logs:** Filterable audit trail by username, action type, and date range.
* **Owner Account Management:** Create, edit, reset passwords, deactivate, or reactivate store owner accounts, plus admin password management.

---

## Scope & Limitations

To clearly define the system boundaries for project evaluation, TindaTracker currently has the following limitations:

1. **Manual Credential Proofing (No Automated Document Verification):**
   During store owner sign-up, the System Administrator reviews uploaded credential photos (Barangay Clearance, BIR Registration, and Mayor's Permit) through visual inspection only. The system does **not** currently include automated OCR, image tampering detection, QR verification, or integration with external government registries (such as BIR, DTI, or LGU permit databases) to programmatically prove that submitted documents are authentic or valid.
2. **Backend Operations Only (No Customer-Facing POS / Sales Tracking):**
   TindaTracker intentionally excludes daily retail sales, customer checkout, barcode scanning, and *utang* (customer credit) tracking. Because outgoing retail sales are not recorded, product quantities represent recorded inventory inflows (starting quantity + restocking trips + deliveries − spoilage) rather than real-time remaining shelf counts after sales.
3. **No Cryptographic Password Hashing or Self-Service Email/SMS Recovery:**
   Passwords are validated for strength and blocked against SQL-injection characters, but are currently stored directly in the database without one-way cryptographic hashing (such as BCrypt or PBKDF2). Password recovery is handled manually by the System Administrator via **Reset Password**, as there is no automated email or SMS OTP service.
4. **No Native File Export (PDF / Excel / CSV):**
   Financial summaries, supplier balances, and activity logs are viewed as live interactive dashboards and tables inside the browser. Dedicated one-click PDF or Excel report export is not yet built in and is planned as a future enhancement.
5. **Client-Side Anti-Inspect Limitations:**
   The global script disables right-click context menus and common DevTools keyboard shortcuts (`F12`, `Ctrl+Shift+I/J/C/K`, `Ctrl+U`), which deters casual inspection, but browser-level developer tools accessed via the browser's main menu cannot be blocked purely from client-side JavaScript.
6. **Local Hosting & Single-Account-Per-Store Model:**
   The system is built to run locally on a store owner/admin machine using a local MySQL database (`localhost`). It does not include cloud synchronization, automated off-site backups, or multi-staff/cashier sub-roles under one store owner account.

---

## Target Users

| User | Role |
| :--- | :--- |
| **Store Owners** | Log restocking trips, direct vendor deliveries, partial/full supplier payments, and spoiled goods; monitor cash outflows, debts, and losses. |
| **System Administrator / Developer** | Review and approve/reject store owner sign-up requests, manage owner accounts, monitor activity logs and error rates, and maintain local database configurations. |

---

## Social Impact — UN Sustainable Development Goals (SDGs)

* **Primary — SDG #8 (Decent Work and Economic Growth):** Improves financial transparency, debt tracking, and operational efficiency for family-run micro-retail enterprises.
* **Secondary — SDG #12 (Responsible Consumption and Production):** Systematically quantifies perishable food waste so store owners can adjust order quantities and reduce preventable spoilage.
* **Tertiary — SDG #9 (Industry, Innovation, and Infrastructure):** Replaces error-prone manual notebooks with an accessible, locally hosted web application that operates without requiring continuous internet access.

---

## Tech Stack

* **Framework:** ASP.NET Core MVC (`.NET 10.0`)
* **ORM & Migrations:** Entity Framework Core 10 + local `dotnet-ef` tool (`dotnet-tools`)
* **Database Provider:** Oracle `MySql.EntityFrameworkCore` (`10.*`)
* **Database Server & GUI:** MySQL managed via HeidiSQL
* **Frontend:** Razor Views, Custom Night Sky CSS (`admin.css`, `login.css`), Vanilla JavaScript, Chart.js

---

## Project Structure

```text
TindaTracker/
├── Controllers/          # AccountController, AdminController, OwnerController, Delivery/Product/Spoilage/Supplier/Trip
├── Data/                 # AppDbContext with global Active-status query filters
├── Migrations/           # EF Core database migrations
├── Models/               # Entities (User, SignUpRequest, ActivityLog, Supplier, Product, etc.)
├── Properties/           # launchSettings.json
├── UploadedCredentials/  # Server-side folder for sign-up credential images (not publicly served)
├── Views/                # Account, Admin, Owner, and Shared layouts
├── wwwroot/              # Static assets (css, js, icons)
├── dotnet-tools/         # Local EF Core CLI tool binaries (excluded from Git)
├── appsettings.json      # Database connection string configuration
└── Program.cs            # Service setup, session config, and default Admin seeding
```

---

## Local Setup & Installation

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* MySQL Server (e.g., via XAMPP, Laragon, or MySQL Community Server) + HeidiSQL

### 1. Configure the Database Connection
Update the `"Default"` connection string in `appsettings.json` (or `appsettings.Development.json`) to match your local MySQL credentials:

```json
"ConnectionStrings": {
  "Default": "server=localhost;port=3306;database=tindatracker;user=root;password=your_password;"
}
```

### 2. Apply EF Core Migrations
Using your local `dotnet-ef` tool (from the project root):

```bash
dotnet tool restore
dotnet ef database update
```

*(If running your local `dotnet-tools` executable directly, invoke the `dotnet-ef` binary inside `dotnet-tools/` with `database update`.)*

### 3. Run the Application
```bash
dotnet build
dotnet run
```

### 4. Default Seeded Administrator Account
On first launch, `Program.cs` seeds a default System Administrator account if none exists:
* **Username:** `admin`
* **Password:** `admin123`