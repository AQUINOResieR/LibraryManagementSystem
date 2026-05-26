using System.ComponentModel.DataAnnotations;

namespace LibraryMS.Models.ViewModels
{
    public class ChangeMemberRoleViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Role is required")]
        [Display(Name = "New Role")]
        public string NewRole { get; set; } = "Member";

        public List<string> AvailableRoles { get; set; } = new() { "Admin", "Librarian", "Member" };
    }
}
