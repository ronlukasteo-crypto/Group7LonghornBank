using Microsoft.AspNetCore.Identity;
using System.Text;

//TODO: Update these using statements to include your project name
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

//TODO: Upddate this namespace to match your project name
namespace Group7LonghornBank.Utilities
{
    public static class AddUser
    {
        public async static Task<IdentityResult> AddUserWithRoleAsync(AddUserModel aum, UserManager<AppUser> userManager, AppDbContext _context)
        {
            //check to see if the user already exists in the database
            AppUser dbUser = await userManager.FindByEmailAsync(aum.User.Email);

            //create a variable for result
            IdentityResult result;

            //if user hasn't been created, then add them
            if (dbUser == null)
            {
                try
                {
                    //NOTE: Attempt to add the user using the UserManager
                    //Read the password of the user
                    result = await userManager.CreateAsync(aum.User, aum.Password);
                }
                catch (Exception ex)
                {
                    StringBuilder msg = new StringBuilder();
                    msg.Append("There was an error adding the user with the email ");
                    msg.Append(aum.User.Email);
                    msg.Append(". This often happens because you are missing a required field on AppUser");
                    throw new Exception(msg.ToString(), ex);
                }
                //if the user was not added succesfully, throw an exception
                //so the user knows what happened
                if (result.Succeeded == false)
                {
                    //Create a new string builder object to hold the error message(s)
                    StringBuilder msg = new StringBuilder();

                    //loop through all of the errors and add them to the message
                    foreach (var error in result.Errors)
                    {
                        msg.AppendLine(error.ToString());
                    }

                    //throw a new exception to tell the user something is wrong
                    throw new Exception("The user " + aum.User.Email + " can't be added: " + msg.ToString());
                }

                dbUser = await userManager.FindByEmailAsync(aum.User.Email);
            }
            else //user is already in database
            {
                //Seeding must not create duplicates or change an existing user, so skip the
                //create step. We still make sure the user is in the right role below.
                result = IdentityResult.Success;
            }

            //Add the user to the role specified in the AddUserRoleModel
            if (await userManager.IsInRoleAsync(dbUser, aum.RoleName) == false)
            {
                IdentityResult roleResult = await userManager.AddToRoleAsync(dbUser, aum.RoleName);
                if (roleResult.Succeeded == false)
                {
                    StringBuilder roleMsg = new StringBuilder();
                    foreach (var error in roleResult.Errors)
                    {
                        roleMsg.AppendLine(error.ToString());
                    }
                    throw new Exception("User " + aum.User.Email + " can't be added to the role " + aum.RoleName + ": " + roleMsg.ToString());
                }
            }

            return result;
        }
    }
    public class AddUserModel
    {
        public AppUser User { get; set; }
        public String Password { get; set; }
        public String RoleName { get; set; }
    }
}
