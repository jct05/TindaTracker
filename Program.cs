using Microsoft.EntityFrameworkCore;
using TindaTracker.Data;
using TindaTracker.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

//making session
builder.Services.AddSession();

//enabling connection to the db in the heidisql
var conn = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<AppDbContext>(options =>options.UseMySQL(conn!));

var app = builder.Build();
//------------------------------------------------------------
// INITIALIZING A SYSTEM ADMINISTRATOR USER IN THE USER TABLE
//-------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    db.Database.Migrate();

    //checks if the sysadmin alreaday exists so it doesnt duplicate every time evry launch
    if(!db.Users.Any(u => u.Role == Roles.SysAdmin))
    {
        db.Users.Add(new User
        {
            Username = "admin",
            Password = "admin123",
            FirstName = "JC",
            LastName = "Tolentino",
            Role = Roles.SysAdmin
        });
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

else
{
    app.UseHttpsRedirection();
}


app.UseRouting();

//usage of the session
app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}")
    .WithStaticAssets();


app.Run();
