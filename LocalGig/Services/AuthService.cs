using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using LocalGig.Data;
using LocalGig.Models;

namespace LocalGig.Services;

public class AuthService(AppDatabase database)
{
    private const string SessionKey = "session_user_id";
    public User? CurrentUser { get; private set; }

    public static string NewSalt() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
    public static string Hash(string password, string salt)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(salt + password));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string? ValidateRegistration(string fullName, string email, string phone, string barangay, string password)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 3) return "Please enter your full name.";
        if (!Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) return "Please enter a valid email address.";
        if (!Regex.IsMatch(phone.Replace(" ", ""), @"^(09|\+639)\d{9}$")) return "Mobile number must look like 0917 123 4567.";
        if (string.IsNullOrWhiteSpace(barangay)) return "Please enter your barangay.";
        if (password.Length < 6) return "Password must be at least 6 characters.";
        return null;
    }

    public async Task<(User? user, string? error)> RegisterAsync(string fullName, string email, string phone, string barangay, string password, string role)
    {
        var error = ValidateRegistration(fullName, email, phone, barangay, password);
        if (error is not null) return (null, error);
        if (role is not (Roles.Client or Roles.Worker)) return (null, "Please choose Client or Worker.");

        var db = await database.GetAsync();
        var mail = email.Trim().ToLowerInvariant();
        if (await db.Table<User>().Where(u => u.Email == mail).CountAsync() > 0)
            return (null, "An account with this email already exists.");

        var salt = NewSalt();
        var user = new User
        {
            FullName = fullName.Trim(), Email = mail, Phone = phone.Trim(), Barangay = barangay.Trim(),
            PasswordSalt = salt, PasswordHash = Hash(password, salt), Role = role,
        };
        await database.RunInTransactionAsync(c =>
        {
            c.Insert(user);
            c.Insert(new Wallet { UserId = user.UserId, Balance = 0 });
            if (role == Roles.Worker) c.Insert(new WorkerProfile { WorkerId = user.UserId });
            c.Insert(new Notification { UserId = user.UserId, Title = "Welcome to Local Gig!", Body = role == Roles.Client ? "Post your first gig with the + button." : "Set up your profile, then find gigs near you.", Link = role == Roles.Client ? "//client/post" : "workerprofile" });
        });
        await SetSessionAsync(user);
        return (user, null);
    }

    public async Task<(User? user, string? error)> LoginAsync(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return (null, "Enter your email and password.");
        var db = await database.GetAsync();
        var mail = email.Trim().ToLowerInvariant();
        var user = await db.Table<User>().Where(u => u.Email == mail).FirstOrDefaultAsync();
        if (user is null || Hash(password, user.PasswordSalt) != user.PasswordHash) return (null, "Incorrect email or password.");
        if (user.IsBlocked) return (null, "This account has been blocked. Please contact support.");
        await SetSessionAsync(user);
        return (user, null);
    }

    public async Task RefreshCurrentAsync()
    {
        if (CurrentUser is null) return;
        var db = await database.GetAsync();
        CurrentUser = await db.FindAsync<User>(CurrentUser.UserId);
    }

    public async Task<string?> ChangePasswordAsync(string current, string next)
    {
        if (CurrentUser is null) return "Not signed in.";
        if (Hash(current, CurrentUser.PasswordSalt) != CurrentUser.PasswordHash) return "Current password is incorrect.";
        if (next.Length < 6) return "New password must be at least 6 characters.";
        CurrentUser.PasswordSalt = NewSalt();
        CurrentUser.PasswordHash = Hash(next, CurrentUser.PasswordSalt);
        var db = await database.GetAsync();
        await db.UpdateAsync(CurrentUser);
        return null;
    }

    public async Task<string?> UpdateProfileAsync(string fullName, string phone, string barangay, string? photoPath = null)
    {
        if (CurrentUser is null) return "Not signed in.";
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 3) return "Please enter your full name.";
        if (!Regex.IsMatch(phone.Replace(" ", ""), @"^(09|\+639)\d{9}$")) return "Mobile number must look like 0917 123 4567.";
        if (string.IsNullOrWhiteSpace(barangay)) return "Please enter your barangay.";
        CurrentUser.FullName = fullName.Trim(); CurrentUser.Phone = phone.Trim(); CurrentUser.Barangay = barangay.Trim();
        if (photoPath is not null) CurrentUser.PhotoPath = photoPath;
        var db = await database.GetAsync();
        await db.UpdateAsync(CurrentUser);
        return null;
    }

    public async Task<User?> RestoreSessionAsync()
    {
        var id = Preferences.Get(SessionKey, 0);
        if (id == 0) return null;
        var db = await database.GetAsync();
        var user = await db.FindAsync<User>(id);
        if (user is null || user.IsBlocked) { Logout(); return null; }
        CurrentUser = user;
        return user;
    }

    private Task SetSessionAsync(User user)
    {
        CurrentUser = user;
        Preferences.Set(SessionKey, user.UserId);
        return Task.CompletedTask;
    }

    public void Logout()
    {
        CurrentUser = null;
        Preferences.Remove(SessionKey);
    }
}
