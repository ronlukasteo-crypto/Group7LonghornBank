using Microsoft.AspNetCore.Identity;
using System.Text;
using System.Threading.Tasks;

namespace Group7LonghornBank.Seeding
{
    public class SeedRoles
    {
        public static async Task AddAllRoles(RoleManager<IdentityRole> roleManager)
        {
            // Exactly these three names, with this capitalization, because
            // [Authorize(Roles = ...)] and User.IsInRole(...) compare the text.
            String[] roleNames = { "Customer", "Employee", "Admin" };

            foreach (String roleName in roleNames)
            {
                //if the role doesn't exist, add it
                if (await roleManager.RoleExistsAsync(roleName) == false)
                {
                    IdentityResult result = await roleManager.CreateAsync(new IdentityRole(roleName));
                    if (result.Succeeded == false)
                    {
                        StringBuilder msg = new StringBuilder();
                        foreach (var error in result.Errors)
                        {
                            msg.AppendLine(error.ToString());
                        }
                        throw new Exception("The role " + roleName + " can't be added: " + msg.ToString());
                    }
                }
            }
        }
    }
}
