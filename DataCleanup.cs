using Microsoft.EntityFrameworkCore;
using HostelProject.Data;

namespace HostelProject
{
    public class DataCleanup
    {
        public static void DeleteSpecificAccounts(HostelContext context)
        {
            // Delete user accounts with specific student codes
            var studentCodesToDelete = new[] { "203119", "203110", "213032" };
            
            var usersToDelete = context.Users
                .Where(u => studentCodesToDelete.Contains(u.Username))
                .ToList();
            
            if (usersToDelete.Any())
            {
                context.Users.RemoveRange(usersToDelete);
                context.SaveChanges();
                Console.WriteLine($"Deleted {usersToDelete.Count} user accounts");
            }
            else
            {
                Console.WriteLine("No accounts found with those student codes");
            }
        }
    }
}
