using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Pages.Admin {
    public class AdminAccountsViewModel(SecureSessionController sessionController) : AdminPageModel(sessionController) {
        public record class AccountRow(BunnyUser User, BunnyLicense[] Licenses);

        public List<AccountRow> Accounts { get; set; } = [];

        public IActionResult OnGet() {
            if(Authorize() is IActionResult denied) {
                return denied;
            }

            List<BunnyLicense> licenses = BunnyLicenseConfig.Load().Licenses;
            Accounts = [.. BunnyUserConfig.Load().Users
                .OrderBy(x => x.Username, StringComparer.OrdinalIgnoreCase)
                .Select(user => new AccountRow(user, [.. licenses.Where(x => x.UserId == user.UserID)]))];

            return Page();
        }
    }
}
