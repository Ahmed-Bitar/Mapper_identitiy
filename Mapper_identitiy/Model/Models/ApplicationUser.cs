using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mapper_identitiy.Model.Models
{
    public class ApplicationUser : IdentityUser<int>
    {
<<<<<<< HEAD
=======
        internal object AspNetUsers;
>>>>>>> bfcbdca1f728ea763814390289f399761bdc667d

        public string Name { get; set; }
        public bool IsDeleted { get; set; } = false;

        public string Gender { set; get; }

        public string UserType { get; set; }
        public string PhoneNumber { get; set; }

    }
}
